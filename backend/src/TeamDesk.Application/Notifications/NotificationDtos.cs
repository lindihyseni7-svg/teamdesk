using TeamDesk.Application.Common.Models;

namespace TeamDesk.Application.Notifications;

public record NotificationDto(
    Guid Id,
    string Type,
    string Message,
    Guid? TicketId,
    string? TicketNumber,
    bool IsRead,
    DateTime CreatedAt);

public record NotificationQuery(bool UnreadOnly = false, int Page = 1, int PageSize = 20) : PageQuery(Page, PageSize);

public record UnreadCountDto(int Count);
