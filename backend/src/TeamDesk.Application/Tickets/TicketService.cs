using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Common.Models;
using TeamDesk.Application.Notifications;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Tickets;

public class TicketService(
    IAppDbContext db,
    TicketAccess access,
    IActivityService activity,
    INotificationService notifications,
    IClock clock,
    IValidator<CreateTicketRequest> createValidator,
    IValidator<UpdateTicketRequest> updateValidator,
    IValidator<ChangeTicketStatusRequest> statusValidator) : ITicketService
{
    // ───────────────────────────── Reading ─────────────────────────────

    public async Task<PagedResult<TicketListItemDto>> GetAllAsync(TicketQuery query, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var now = clock.UtcNow;

        var tickets = TicketAccess.VisibleTo(db.Tickets.AsNoTracking(), viewer);

        // Filters: each one is added only when it was sent.
        if (query.Status is not null) tickets = tickets.Where(t => t.Status == query.Status);
        if (query.Priority is not null) tickets = tickets.Where(t => t.Priority == query.Priority);
        if (query.CategoryId is not null) tickets = tickets.Where(t => t.CategoryId == query.CategoryId);
        if (query.AssigneeId is not null) tickets = tickets.Where(t => t.AssigneeId == query.AssigneeId);
        if (query.TeamId is not null) tickets = tickets.Where(t => t.TeamId == query.TeamId);
        if (query.Unassigned == true) tickets = tickets.Where(t => t.AssigneeId == null);

        if (query.Overdue == true)
        {
            tickets = tickets.Where(t =>
                (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.ResolutionDueAt < now);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            tickets = tickets.Where(t => t.Title.ToLower().Contains(term) || ("td-" + t.Number).Contains(term));
        }

        tickets = query.Sort switch
        {
            TicketSort.Oldest => tickets.OrderBy(t => t.CreatedAt),
            TicketSort.DueDate => tickets.OrderBy(t => t.ResolutionDueAt),
            // Priority is stored as text, so the order is written out explicitly.
            TicketSort.Priority => tickets
                .OrderByDescending(t => t.Priority == TicketPriority.Urgent ? 4
                    : t.Priority == TicketPriority.High ? 3
                    : t.Priority == TicketPriority.Medium ? 2 : 1)
                .ThenBy(t => t.ResolutionDueAt),
            _ => tickets.OrderByDescending(t => t.CreatedAt)
        };

        return await tickets
            .Select(t => new TicketListItemDto(
                t.Id,
                "TD-" + t.Number,
                t.Title,
                t.Status.ToString(),
                t.Priority.ToString(),
                t.Category.Name,
                t.Customer.FullName,
                t.Assignee != null ? t.Assignee.FullName : null,
                t.Team != null ? t.Team.Name : null,
                t.CreatedAt,
                t.UpdatedAt,
                t.ResolutionDueAt,
                (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.ResolutionDueAt < now,
                t.IsEscalated))
            .ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<TicketDetailsDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var now = clock.UtcNow;

        return await TicketAccess.VisibleTo(db.Tickets.AsNoTracking(), viewer)
            .Where(t => t.Id == id)
            .Select(t => new TicketDetailsDto(
                t.Id,
                "TD-" + t.Number,
                t.Title,
                t.Description,
                t.Status.ToString(),
                t.Priority.ToString(),
                t.CategoryId,
                t.Category.Name,
                t.CustomerId,
                t.Customer.FullName,
                t.AssigneeId,
                t.Assignee != null ? t.Assignee.FullName : null,
                t.TeamId,
                t.Team != null ? t.Team.Name : null,
                t.CreatedAt,
                t.UpdatedAt,
                t.FirstResponseDueAt,
                t.FirstRespondedAt,
                t.ResolutionDueAt,
                t.ResolvedAt,
                t.ClosedAt,
                t.CloseReason,
                (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.ResolutionDueAt < now,
                t.IsEscalated))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Ticket not found.");
    }

    // ───────────────────────────── Creating and editing ─────────────────────────────

    public async Task<TicketDetailsDto> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var viewer = await access.GetViewerAsync(cancellationToken);

        var customerId = await ResolveCustomerAsync(viewer, request.CustomerId, cancellationToken);
        var category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
        var sla = await db.SlaPolicies.FirstAsync(s => s.Priority == request.Priority, cancellationToken);

        var now = clock.UtcNow;
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            CategoryId = category.Id,
            CustomerId = customerId,
            TeamId = category.DefaultTeamId, // the ticket lands in the queue of the category's team
            CreatedAt = now,
            UpdatedAt = now
        };
        ticket.ApplySla(sla);

        db.Tickets.Add(ticket);
        activity.Log(ticket, ActivityAction.Created, newValue: ticket.Title);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketDetailsDto> UpdateAsync(Guid id, UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(id, viewer, cancellationToken);

        EnsureNotClosed(ticket);
        if (viewer.IsCustomer && ticket.Status != TicketStatus.Open)
        {
            throw new ConflictException("You can edit your ticket only while it is open.");
        }

        if (ticket.CategoryId != request.CategoryId)
        {
            await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
            ticket.CategoryId = request.CategoryId;
        }

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.UpdatedAt = clock.UtcNow;

        activity.Log(ticket, ActivityAction.Updated);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    // ───────────────────────────── Workflow ─────────────────────────────

    public async Task<TicketDetailsDto> ChangeStatusAsync(Guid id, ChangeTicketStatusRequest request, CancellationToken cancellationToken)
    {
        await statusValidator.ValidateAndThrowAsync(request, cancellationToken);
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(id, viewer, cancellationToken);

        TicketPermissions.EnsureCanChangeStatus(viewer, ticket, request.Status);

        if (request.Status == TicketStatus.InProgress && ticket.AssigneeId is null)
        {
            throw new ConflictException("Assign the ticket before starting work on it.");
        }

        var wasActive = ticket.IsOpen;
        if (request.Status == TicketStatus.Closed && wasActive && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ConflictException("A reason is required to close a ticket that was not resolved.");
        }

        var oldStatus = ticket.Status;
        ticket.ChangeStatus(request.Status, clock.UtcNow, request.Reason?.Trim());

        activity.Log(ticket, ActivityAction.StatusChanged, oldStatus.ToString(), ticket.Status.ToString());
        await NotifyStatusChangeAsync(ticket, viewer, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<TicketDetailsDto> ChangePriorityAsync(Guid id, ChangeTicketPriorityRequest request, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(id, viewer, cancellationToken);
        EnsureNotClosed(ticket);

        if (ticket.Priority == request.Priority)
        {
            return await GetByIdAsync(id, cancellationToken);
        }

        var oldPriority = ticket.Priority;
        var sla = await db.SlaPolicies.FirstAsync(s => s.Priority == request.Priority, cancellationToken);

        ticket.Priority = request.Priority;
        ticket.ApplySla(sla); // deadlines are recalculated from the creation time
        ticket.UpdatedAt = clock.UtcNow;

        activity.Log(ticket, ActivityAction.PriorityChanged, oldPriority.ToString(), ticket.Priority.ToString());
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    // ───────────────────────────── Assignment ─────────────────────────────

    /// <summary>An agent takes an unassigned ticket from their team's queue.</summary>
    public async Task<TicketDetailsDto> ClaimAsync(Guid id, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(id, viewer, cancellationToken);
        EnsureNotClosed(ticket);

        if (ticket.AssigneeId is not null)
        {
            throw new ConflictException("This ticket is already assigned.");
        }

        if (ticket.TeamId != viewer.TeamId)
        {
            throw new ForbiddenException("You can only claim tickets from your own team.");
        }

        ticket.AssigneeId = viewer.Id;
        ticket.UpdatedAt = clock.UtcNow;

        var name = await GetUserNameAsync(viewer.Id, cancellationToken);
        activity.Log(ticket, ActivityAction.Assigned, newValue: name);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    /// <summary>A manager or admin assigns (or unassigns with null) a ticket.</summary>
    public async Task<TicketDetailsDto> AssignAsync(Guid id, AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(id, viewer, cancellationToken);
        EnsureNotClosed(ticket);

        var oldName = ticket.AssigneeId is null ? null : await GetUserNameAsync(ticket.AssigneeId.Value, cancellationToken);

        if (request.AssigneeId is null)
        {
            ticket.AssigneeId = null;
            activity.Log(ticket, ActivityAction.Unassigned, oldValue: oldName);
        }
        else
        {
            var assignee = await db.Users.FirstOrDefaultAsync(u => u.Id == request.AssigneeId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (!assignee.IsActive || assignee.Role is not (UserRole.Agent or UserRole.Manager))
            {
                throw new ConflictException("Tickets can only be assigned to active agents or managers.");
            }

            ticket.AssigneeId = assignee.Id;
            ticket.TeamId = assignee.TeamId ?? ticket.TeamId; // the ticket follows the assignee's team
            activity.Log(ticket, ActivityAction.Assigned, oldName, assignee.FullName);

            if (assignee.Id != viewer.Id)
            {
                await notifications.NotifyAsync(assignee.Id, NotificationType.TicketAssigned,
                    $"{ticket.DisplayNumber} \"{ticket.Title}\" was assigned to you.", ticket, sendEmail: true, cancellationToken);
            }
        }

        ticket.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    // ───────────────────────────── Helpers ─────────────────────────────

    /// <summary>Tells the customer and the assignee about a status change, but never the person who made it.</summary>
    private async Task NotifyStatusChangeAsync(Ticket ticket, Viewer actor, CancellationToken cancellationToken)
    {
        var statusText = ticket.Status == TicketStatus.InProgress ? "in progress" : ticket.Status.ToString().ToLower();
        var nowText = $"{ticket.DisplayNumber} is now {statusText}.";

        if (ticket.CustomerId != actor.Id)
        {
            var message = ticket.Status == TicketStatus.Resolved
                ? $"{ticket.DisplayNumber} was resolved. Close it if the problem is fixed, or reopen it if not."
                : nowText;

            // An email only for "Resolved", the moment the customer needs to act.
            await notifications.NotifyAsync(ticket.CustomerId, NotificationType.StatusChanged, message, ticket,
                sendEmail: ticket.Status == TicketStatus.Resolved, cancellationToken);
        }

        if (ticket.AssigneeId is not null && ticket.AssigneeId != actor.Id)
        {
            await notifications.NotifyAsync(ticket.AssigneeId.Value, NotificationType.StatusChanged,
                nowText, ticket, sendEmail: false, cancellationToken);
        }
    }

    private async Task<Guid> ResolveCustomerAsync(Viewer viewer, Guid? requestedCustomerId, CancellationToken cancellationToken)
    {
        // Customers always open tickets for themselves.
        if (viewer.IsCustomer)
        {
            return viewer.Id;
        }

        // Staff open tickets on behalf of a customer (e.g. after a phone call).
        if (requestedCustomerId is null)
        {
            throw new ConflictException("Choose the customer this ticket is for.");
        }

        var isCustomer = await db.Users.AnyAsync(
            u => u.Id == requestedCustomerId && u.Role == UserRole.Customer && u.IsActive, cancellationToken);

        return isCustomer ? requestedCustomerId.Value : throw new NotFoundException("Customer not found.");
    }

    private async Task<Category> GetActiveCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        return await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive, cancellationToken)
            ?? throw new NotFoundException("Category not found.");
    }

    private async Task<string> GetUserNameAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync(cancellationToken);
    }

    private static void EnsureNotClosed(Ticket ticket)
    {
        if (ticket.Status == TicketStatus.Closed)
        {
            throw new ConflictException("Closed tickets cannot be changed.");
        }
    }
}
