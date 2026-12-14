using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Dashboard;

/// <summary>
/// Counting (COUNT, GROUP BY) happens in the database. Averages are calculated in C# from a small
/// list of timestamps, which keeps the code easy to read. With millions of tickets you would move
/// them into SQL as well.
/// </summary>
public class DashboardService(IAppDbContext db, TicketAccess access, IClock clock) : IDashboardService
{
    public async Task<MyDashboardDto> GetMineAsync(CancellationToken cancellationToken)
    {
        var viewer = await access.GetViewerAsync(cancellationToken);
        var now = clock.UtcNow;
        var tickets = TicketAccess.VisibleTo(db.Tickets.AsNoTracking(), viewer);

        var byStatus = await tickets
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var overdue = await tickets.CountAsync(t =>
            (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.ResolutionDueAt < now, cancellationToken);

        var assignedToMe = await tickets.CountAsync(t =>
            t.AssigneeId == viewer.Id && (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress), cancellationToken);

        var unassignedInTeam = viewer.TeamId is null ? 0 : await tickets.CountAsync(t =>
            t.TeamId == viewer.TeamId && t.AssigneeId == null && t.Status == TicketStatus.Open, cancellationToken);

        return new MyDashboardDto(
            byStatus.GetValueOrDefault(TicketStatus.Open),
            byStatus.GetValueOrDefault(TicketStatus.InProgress),
            byStatus.GetValueOrDefault(TicketStatus.Resolved),
            byStatus.GetValueOrDefault(TicketStatus.Closed),
            overdue,
            assignedToMe,
            unassignedInTeam);
    }

    public async Task<OverviewDto> GetOverviewAsync(int days, CancellationToken cancellationToken)
    {
        days = Math.Clamp(days, 1, 365);
        var now = clock.UtcNow;
        var from = now.Date.AddDays(-(days - 1)); // e.g. last 7 days = today + 6 days before

        var tickets = db.Tickets.AsNoTracking();

        var createdInPeriod = await tickets.CountAsync(t => t.CreatedAt >= from, cancellationToken);
        var escalatedInPeriod = await tickets.CountAsync(t => t.EscalatedAt >= from, cancellationToken);
        var openNow = await tickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress, cancellationToken);
        var overdueNow = await tickets.CountAsync(t =>
            (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.ResolutionDueAt < now, cancellationToken);

        var byStatus = await tickets
            .GroupBy(t => t.Status)
            .Select(g => new CountByKey(g.Key.ToString(), g.Count()))
            .ToListAsync(cancellationToken);

        var openByPriority = await tickets
            .Where(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress)
            .GroupBy(t => t.Priority)
            .Select(g => new CountByKey(g.Key.ToString(), g.Count()))
            .ToListAsync(cancellationToken);

        // Only the timestamps we need, for the averages and the chart.
        var createdDates = await tickets
            .Where(t => t.CreatedAt >= from)
            .Select(t => new { t.CreatedAt, t.FirstRespondedAt })
            .ToListAsync(cancellationToken);

        var resolved = await tickets
            .Where(t => t.ResolvedAt >= from)
            .Select(t => new { t.CreatedAt, ResolvedAt = t.ResolvedAt!.Value, t.ResolutionDueAt })
            .ToListAsync(cancellationToken);

        var firstResponseMinutes = createdDates
            .Where(t => t.FirstRespondedAt is not null)
            .Select(t => (t.FirstRespondedAt!.Value - t.CreatedAt).TotalMinutes)
            .ToList();

        var perDay = Enumerable.Range(0, days)
            .Select(i => DateOnly.FromDateTime(from.AddDays(i)))
            .Select(day => new DailyCount(
                day,
                createdDates.Count(t => DateOnly.FromDateTime(t.CreatedAt) == day),
                resolved.Count(t => DateOnly.FromDateTime(t.ResolvedAt) == day)))
            .ToList();

        return new OverviewDto(
            days,
            createdInPeriod,
            resolved.Count,
            openNow,
            overdueNow,
            escalatedInPeriod,
            AverageOrNull(firstResponseMinutes),
            AverageOrNull(resolved.Select(t => (t.ResolvedAt - t.CreatedAt).TotalHours)),
            PercentOrNull(resolved.Count(t => t.ResolvedAt <= t.ResolutionDueAt), resolved.Count),
            byStatus,
            openByPriority,
            perDay);
    }

    public async Task<IReadOnlyList<AgentPerformanceDto>> GetAgentPerformanceAsync(int days, CancellationToken cancellationToken)
    {
        days = Math.Clamp(days, 1, 365);
        var from = clock.UtcNow.Date.AddDays(-(days - 1));

        var agents = await db.Users.AsNoTracking()
            .Where(u => u.IsActive && (u.Role == UserRole.Agent || u.Role == UserRole.Manager))
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, TeamName = u.Team != null ? u.Team.Name : null })
            .ToListAsync(cancellationToken);

        var openAssigned = await db.Tickets.AsNoTracking()
            .Where(t => t.AssigneeId != null && (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress))
            .GroupBy(t => t.AssigneeId!.Value)
            .Select(g => new { AgentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AgentId, x => x.Count, cancellationToken);

        var resolved = await db.Tickets.AsNoTracking()
            .Where(t => t.AssigneeId != null && t.ResolvedAt >= from)
            .Select(t => new { AgentId = t.AssigneeId!.Value, t.CreatedAt, ResolvedAt = t.ResolvedAt!.Value, t.ResolutionDueAt })
            .ToListAsync(cancellationToken);

        return agents
            .Select(agent =>
            {
                var mine = resolved.Where(t => t.AgentId == agent.Id).ToList();
                return new AgentPerformanceDto(
                    agent.Id,
                    agent.FullName,
                    agent.TeamName,
                    openAssigned.GetValueOrDefault(agent.Id),
                    mine.Count,
                    AverageOrNull(mine.Select(t => (t.ResolvedAt - t.CreatedAt).TotalHours)),
                    PercentOrNull(mine.Count(t => t.ResolvedAt <= t.ResolutionDueAt), mine.Count));
            })
            .ToList();
    }

    private static double? AverageOrNull(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : Math.Round(list.Average(), 1);
    }

    private static double? PercentOrNull(int part, int total) =>
        total == 0 ? null : Math.Round(100.0 * part / total, 1);
}
