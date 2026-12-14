using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Activity;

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

public record ActivityQuery(Guid? ActorId = null, Guid? TicketId = null, ActivityAction? Action = null,
    DateTime? From = null, DateTime? To = null, int Page = 1, int PageSize = 50) : PageQuery(Page, PageSize);
