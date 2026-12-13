using TeamDesk.Domain.Enums;

namespace TeamDesk.Domain.Entities;

public class SlaPolicy
{
    public int Id { get; set; }
    public TicketPriority Priority { get; set; }
    public int FirstResponseMinutes { get; set; }
    public int ResolutionMinutes { get; set; }

    public DateTime FirstResponseDueAt(DateTime createdAtUtc) =>
        createdAtUtc.AddMinutes(FirstResponseMinutes);

    public DateTime ResolutionDueAt(DateTime createdAtUtc) =>
        createdAtUtc.AddMinutes(ResolutionMinutes);
}
