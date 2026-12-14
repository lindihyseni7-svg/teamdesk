using TeamDesk.Domain.Enums;

namespace TeamDesk.Domain.Entities;

/// <summary>An in-app notification, shown under the bell icon.</summary>
public class Notification
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;

    public Guid? TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
