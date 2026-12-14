using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeamDesk.Application.Common;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Notifications;

public class NotificationService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IClock clock,
    IOptions<AppOptions> appOptions) : INotificationService
{
    public async Task NotifyAsync(Guid userId, NotificationType type, string message, Ticket? ticket, bool sendEmail,
        CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => new { u.Email, u.FullName, u.IsActive })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null || !user.IsActive)
        {
            return;
        }

        var now = clock.UtcNow;
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Message = message,
            Ticket = ticket,
            CreatedAt = now
        });

        if (sendEmail)
        {
            db.EmailOutbox.Add(new EmailMessage
            {
                Id = Guid.NewGuid(),
                ToEmail = user.Email,
                Subject = ticket is null ? "TeamDesk notification" : $"[{ticket.DisplayNumber}] {ticket.Title}",
                Body = BuildEmailBody(user.FullName, message, ticket),
                CreatedAt = now
            });
        }
    }

    public async Task<PagedResult<NotificationDto>> GetMineAsync(NotificationQuery query, CancellationToken cancellationToken)
    {
        var notifications = db.Notifications.AsNoTracking().Where(n => n.UserId == currentUser.Id);
        if (query.UnreadOnly)
        {
            notifications = notifications.Where(n => !n.IsRead);
        }

        return await notifications
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto(
                n.Id,
                n.Type.ToString(),
                n.Message,
                n.TicketId,
                n.Ticket != null ? "TD-" + n.Ticket.Number : null,
                n.IsRead,
                n.CreatedAt))
            .ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(CancellationToken cancellationToken)
    {
        var count = await db.Notifications.CountAsync(n => n.UserId == currentUser.Id && !n.IsRead, cancellationToken);
        return new UnreadCountDto(count);
    }

    public async Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");

        notification.IsRead = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken)
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == currentUser.Id && !n.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var notification in unread)
        {
            notification.IsRead = true;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private string BuildEmailBody(string fullName, string message, Ticket? ticket)
    {
        var body = $"Hi {fullName},\n\n{message}\n";

        if (ticket is not null)
        {
            body += $"\nOpen the ticket: {appOptions.Value.FrontendUrl.TrimEnd('/')}/tickets/{ticket.Id}\n";
        }

        return body + "\n— TeamDesk";
    }
}
