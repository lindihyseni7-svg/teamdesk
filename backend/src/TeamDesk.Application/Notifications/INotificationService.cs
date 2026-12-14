using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Notifications;

public interface INotificationService
{
    /// <summary>
    /// Adds an in-app notification (and, if asked, an email to the outbox).
    /// Like the activity log, it is saved by the caller's SaveChanges.
    /// </summary>
    Task NotifyAsync(Guid userId, NotificationType type, string message, Ticket? ticket, bool sendEmail,
        CancellationToken cancellationToken);

    Task<PagedResult<NotificationDto>> GetMineAsync(NotificationQuery query, CancellationToken cancellationToken);
    Task<UnreadCountDto> GetUnreadCountAsync(CancellationToken cancellationToken);
    Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken);
    Task MarkAllAsReadAsync(CancellationToken cancellationToken);
}
