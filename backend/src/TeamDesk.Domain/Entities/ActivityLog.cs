using TeamDesk.Domain.Enums;

namespace TeamDesk.Domain.Entities;

/// <summary>One line in a ticket's history, e.g. "Dren changed status from Open to InProgress".</summary>
public class ActivityLog
{
    public long Id { get; set; }

    public Guid? TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    /// <summary>Null when the system did it (for example the SLA background job).</summary>
    public Guid? ActorId { get; set; }
    public User? Actor { get; set; }

    public ActivityAction Action { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime CreatedAt { get; set; }
}
