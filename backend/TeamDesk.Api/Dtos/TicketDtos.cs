using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

/// <summary>Short version used in lists.</summary>
public record TicketListItemDto(
    Guid Id,
    string Number,
    string Title,
    string Status,
    string Priority,
    string CategoryName,
    string CustomerName,
    string? AssigneeName,
    string? TeamName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime ResolutionDueAt,
    bool IsOverdue,
    bool IsEscalated);

/// <summary>Full version used on the ticket page.</summary>
public record TicketDetailsDto(
    Guid Id,
    string Number,
    string Title,
    string Description,
    string Status,
    string Priority,
    int CategoryId,
    string CategoryName,
    Guid CustomerId,
    string CustomerName,
    Guid? AssigneeId,
    string? AssigneeName,
    int? TeamId,
    string? TeamName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime FirstResponseDueAt,
    DateTime? FirstRespondedAt,
    DateTime ResolutionDueAt,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    string? CloseReason,
    bool IsOverdue,
    bool IsEscalated);

public enum TicketSort
{
    Newest,
    Oldest,
    Priority,
    DueDate
}

public record TicketQuery(
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    int? CategoryId = null,
    Guid? AssigneeId = null,
    int? TeamId = null,
    bool? Unassigned = null,
    bool? Overdue = null,
    string? Search = null,
    TicketSort Sort = TicketSort.Newest,
    int Page = 1,
    int PageSize = 20) : PageQuery(Page, PageSize);

/// <summary>CustomerId is only used when a staff member opens a ticket for a customer.</summary>
public record CreateTicketRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(5000)] string Description,
    [Range(1, int.MaxValue)] int CategoryId,
    TicketPriority Priority = TicketPriority.Medium,
    Guid? CustomerId = null);

public record UpdateTicketRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(5000)] string Description,
    [Range(1, int.MaxValue)] int CategoryId);

public record ChangeTicketStatusRequest(TicketStatus Status, [MaxLength(500)] string? Reason = null);

public record ChangeTicketPriorityRequest(TicketPriority Priority);

public record AssignTicketRequest(Guid? AssigneeId);
