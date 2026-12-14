using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Activity;

public interface IActivityService
{
    /// <summary>
    /// Adds a history line. It is NOT saved here: it is saved together with the ticket change,
    /// in the same SaveChanges call, so the change and its history never get out of sync.
    /// </summary>
    void Log(Ticket ticket, ActivityAction action, string? oldValue = null, string? newValue = null);

    /// <summary>Same as <see cref="Log"/>, for actions done by the system (background jobs).</summary>
    void LogSystem(Ticket ticket, ActivityAction action, string? oldValue = null, string? newValue = null);

    Task<IReadOnlyList<ActivityDto>> GetForTicketAsync(Guid ticketId, CancellationToken cancellationToken);
    Task<PagedResult<ActivityDto>> GetAllAsync(ActivityQuery query, CancellationToken cancellationToken);
}
