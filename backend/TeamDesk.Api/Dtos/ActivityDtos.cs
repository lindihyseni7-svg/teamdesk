
namespace TeamDesk.Dtos;

public record ActivityDto(
    long Id,
    Guid? TicketId,
    string? TicketNumber,
    Guid? ActorId,
    string ActorName,
    string Action,
    string? OldValue,
    string? NewValue,
    DateTime CreatedAt);

public record ActivityQuery(ActivityAction? Action = null, int Page = 1, int PageSize = 50) : PageQuery(Page, PageSize);
