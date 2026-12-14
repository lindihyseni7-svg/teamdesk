using Microsoft.EntityFrameworkCore;

namespace TeamDesk.Services;

/// <summary>The signed-in user, with the team they belong to.</summary>
public record Viewer(Guid Id, UserRole Role, int? TeamId)
{
    public bool IsCustomer => Role == UserRole.Customer;
    public bool IsAgent => Role == UserRole.Agent;
    public bool IsManagerOrAdmin => Role is UserRole.Manager or UserRole.Admin;
}

/// <summary>
/// Answers "which tickets can this user see?". Used by tickets, comments and attachments,
/// so the rule lives in one place:
///   Customer → only their own tickets
///   Agent    → tickets of their team, or assigned to them
///   Manager / Admin → every ticket
/// </summary>
public class TicketAccess(AppDbContext db, ICurrentUser currentUser)
{
    public async Task<Viewer> GetViewerAsync(CancellationToken cancellationToken)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.Id == currentUser.Id)
            .Select(u => new Viewer(u.Id, u.Role, u.TeamId))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new UnauthorizedException("User not found.");
    }

    public static IQueryable<Ticket> VisibleTo(IQueryable<Ticket> tickets, Viewer viewer)
    {
        return viewer.Role switch
        {
            UserRole.Customer => tickets.Where(t => t.CustomerId == viewer.Id),
            UserRole.Agent => tickets.Where(t => t.AssigneeId == viewer.Id || (t.TeamId != null && t.TeamId == viewer.TeamId)),
            _ => tickets
        };
    }

    /// <summary>
    /// Loads a ticket the user is allowed to see. Returns 404 (not 403) for other people's tickets,
    /// so nobody can find out which ticket ids exist.
    /// </summary>
    public async Task<Ticket> GetVisibleTicketAsync(Guid ticketId, Viewer viewer, CancellationToken cancellationToken)
    {
        return await VisibleTo(db.Tickets, viewer).FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException("Ticket not found.");
    }
}

/// <summary>
/// Who may move a ticket to which status. The workflow (which moves exist at all)
/// is in Entities/TicketWorkflow.cs; this class only decides WHO may do them.
/// </summary>
public static class TicketPermissions
{
    public static void EnsureCanChangeStatus(Viewer viewer, Ticket ticket, TicketStatus newStatus)
    {
        if (viewer.IsManagerOrAdmin)
        {
            return; // managers and admins may make every allowed move
        }

        if (viewer.IsCustomer)
        {
            // A customer confirms the fix (close) or says it is not fixed (reopen).
            var confirmsOrReopens = ticket.Status == TicketStatus.Resolved
                && newStatus is TicketStatus.Closed or TicketStatus.Open;

            if (!confirmsOrReopens)
            {
                throw new ForbiddenException("You can only close or reopen a resolved ticket.");
            }

            return;
        }

        // Agents work only on tickets assigned to them, and cannot close unresolved tickets.
        if (ticket.AssigneeId != viewer.Id)
        {
            throw new ForbiddenException("Only the assigned agent can change the status of this ticket.");
        }

        if (newStatus == TicketStatus.Closed && ticket.IsOpen)
        {
            throw new ForbiddenException("Only a manager can close a ticket that was not resolved.");
        }
    }
}
