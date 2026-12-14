using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Attachments;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Notifications;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Comments;

public class CommentService(
    IAppDbContext db,
    TicketAccess access,
    IActivityService activity,
    INotificationService notifications,
    IClock clock,
    IValidator<AddCommentRequest> addValidator,
    IValidator<EditCommentRequest> editValidator) : ICommentService
{
    public async Task<IReadOnlyList<CommentDto>> GetForTicketAsync(Guid ticketId, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        await access.GetVisibleTicketAsync(ticketId, viewer, cancellationToken);

        var comments = db.Comments.AsNoTracking().Where(c => c.TicketId == ticketId);
        if (viewer.IsCustomer)
        {
            comments = comments.Where(c => !c.IsInternal);
        }

        return await comments
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(
                c.Id,
                c.AuthorId,
                c.Author.FullName,
                c.Author.Role.ToString(),
                c.Body,
                c.IsInternal,
                c.CreatedAt,
                c.EditedAt,
                c.Attachments
                    .OrderBy(a => a.CreatedAt)
                    .Select(a => new AttachmentDto(a.Id, a.CommentId, a.FileName, a.ContentType, a.SizeBytes,
                        a.UploadedById, a.UploadedBy.FullName, a.CreatedAt))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }

    public async Task<CommentDto> AddAsync(Guid ticketId, AddCommentRequest request, CancellationToken cancellationToken)
    {
        await addValidator.ValidateAndThrowAsync(request, cancellationToken);
        var viewer = await access.GetViewerAsync(cancellationToken);
        var ticket = await access.GetVisibleTicketAsync(ticketId, viewer, cancellationToken);

        if (ticket.Status == TicketStatus.Closed)
        {
            throw new ConflictException("Closed tickets cannot receive new comments. Open a new ticket instead.");
        }

        if (request.IsInternal && viewer.IsCustomer)
        {
            throw new ForbiddenException("Customers cannot write internal notes.");
        }

        var now = clock.UtcNow;
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            AuthorId = viewer.Id,
            Body = request.Body.Trim(),
            IsInternal = request.IsInternal,
            CreatedAt = now
        };

        // The first public reply from staff stops the "first response" SLA clock.
        if (!viewer.IsCustomer && !request.IsInternal && ticket.FirstRespondedAt is null)
        {
            ticket.FirstRespondedAt = now;
        }

        ticket.UpdatedAt = now;
        db.Comments.Add(comment);
        activity.Log(ticket, ActivityAction.Commented, newValue: request.IsInternal ? "Internal note" : null);
        await NotifyAboutCommentAsync(ticket, viewer, comment, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(comment.Id, cancellationToken);
    }

    public async Task<CommentDto> EditAsync(Guid commentId, EditCommentRequest request, CancellationToken cancellationToken)
    {
        await editValidator.ValidateAndThrowAsync(request, cancellationToken);
        var comment = await GetOwnCommentAsync(commentId, cancellationToken);

        comment.Body = request.Body.Trim();
        comment.EditedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(commentId, cancellationToken);
    }

    public async Task DeleteAsync(Guid commentId, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);

        var comment = viewer.Role == UserRole.Admin
            ? await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken)
                ?? throw new NotFoundException("Comment not found.")
            : await GetOwnCommentAsync(commentId, cancellationToken);

        db.Comments.Remove(comment);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Staff reply → the customer gets an email. Customer reply → the assigned agent gets an in-app notification.
    /// Internal notes never notify the customer.
    /// </summary>
    private async Task NotifyAboutCommentAsync(Ticket ticket, Viewer author, Comment comment, CancellationToken cancellationToken)
    {
        if (!author.IsCustomer && !comment.IsInternal && ticket.CustomerId != author.Id)
        {
            await notifications.NotifyAsync(ticket.CustomerId, NotificationType.NewComment,
                $"New reply on {ticket.DisplayNumber}: {Shorten(comment.Body)}", ticket, sendEmail: true, cancellationToken);
        }

        if (ticket.AssigneeId is not null && ticket.AssigneeId != author.Id)
        {
            await notifications.NotifyAsync(ticket.AssigneeId.Value, NotificationType.NewComment,
                $"New comment on {ticket.DisplayNumber}: {Shorten(comment.Body)}", ticket, sendEmail: false, cancellationToken);
        }
    }

    private static string Shorten(string text) => text.Length <= 80 ? text : text[..77] + "...";

    /// <summary>Authors can change their comment during the first 15 minutes.</summary>
    private async Task<Comment> GetOwnCommentAsync(Guid commentId, CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken)
            ?? throw new NotFoundException("Comment not found.");

        await access.GetVisibleTicketAsync(comment.TicketId, viewer, cancellationToken);

        if (!comment.CanBeEditedBy(viewer.Id, clock.UtcNow))
        {
            throw new ForbiddenException("You can only change your own comments within 15 minutes.");
        }

        return comment;
    }

    private async Task<CommentDto> GetDtoAsync(Guid commentId, CancellationToken cancellationToken)
    {
        return await db.Comments.AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new CommentDto(c.Id, c.AuthorId, c.Author.FullName, c.Author.Role.ToString(), c.Body,
                c.IsInternal, c.CreatedAt, c.EditedAt, new List<AttachmentDto>()))
            .FirstAsync(cancellationToken);
    }
}
