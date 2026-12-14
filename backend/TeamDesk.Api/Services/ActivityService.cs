using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace TeamDesk.Services;

public class ActivityService(AppDbContext db, ICurrentUser currentUser, IClock clock)
{
    public void Log(Ticket ticket, ActivityAction action, string? oldValue = null, string? newValue = null) =>
        Add(ticket, currentUser.Id, action, oldValue, newValue);

    public void LogSystem(Ticket ticket, ActivityAction action, string? oldValue = null, string? newValue = null) =>
        Add(ticket, null, action, oldValue, newValue);

    public async Task<IReadOnlyList<ActivityDto>> GetForTicketAsync(Guid ticketId, CancellationToken cancellationToken)
    {
        return await db.ActivityLogs.AsNoTracking()
            .Where(a => a.TicketId == ticketId)
            .OrderBy(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<ActivityDto>> GetAllAsync(ActivityQuery query, CancellationToken cancellationToken)
    {
        var logs = db.ActivityLogs.AsNoTracking();

        if (query.Action is not null) logs = logs.Where(a => a.Action == query.Action);

        return await logs
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Select(ToDto)
            .ToPagedResultAsync(query, cancellationToken);
    }

    private void Add(Ticket ticket, Guid? actorId, ActivityAction action, string? oldValue, string? newValue)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            Ticket = ticket,
            ActorId = actorId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = clock.UtcNow
        });
    }

    private static readonly Expression<Func<ActivityLog, ActivityDto>> ToDto = a => new ActivityDto(
        a.Id,
        a.TicketId,
        a.Ticket != null ? "TD-" + a.Ticket.Number : null,
        a.ActorId,
        a.Actor != null ? a.Actor.FullName : "System",
        a.Action.ToString(),
        a.OldValue,
        a.NewValue,
        a.CreatedAt);
}
