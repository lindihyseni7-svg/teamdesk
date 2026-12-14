using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Notifications;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Sla;

/// <summary>
/// The logic of the SLA background jobs. It lives here (and not in the job class)
/// so it can be tested with a fake clock, without waiting for timers.
/// </summary>
public class SlaMonitorService(
    IAppDbContext db,
    IActivityService activity,
    INotificationService notifications,
    IClock clock) : ISlaMonitorService
{
    public static readonly TimeSpan AutoCloseAfter = TimeSpan.FromDays(3);

    public async Task<int> EscalateOverdueTicketsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var overdueTickets = await db.Tickets
            .Include(t => t.Team)
            .Where(t => (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && !t.IsEscalated)
            .Where(t => t.ResolutionDueAt < now || (t.FirstRespondedAt == null && t.FirstResponseDueAt < now))
            .ToListAsync(cancellationToken);

        foreach (var ticket in overdueTickets)
        {
            var reason = ticket.ResolutionDueAt < now ? "Resolution time exceeded" : "First response time exceeded";

            ticket.IsEscalated = true;
            ticket.EscalatedAt = now;
            activity.LogSystem(ticket, ActivityAction.Escalated, newValue: reason);

            var message = $"{ticket.DisplayNumber} \"{ticket.Title}\" was escalated: {reason.ToLower()}.";
            foreach (var userId in PeopleToWarn(ticket))
            {
                await notifications.NotifyAsync(userId, NotificationType.TicketEscalated, message, ticket,
                    sendEmail: true, cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return overdueTickets.Count;
    }

    public async Task<int> AutoCloseResolvedTicketsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var resolvedBefore = now - AutoCloseAfter;

        var tickets = await db.Tickets
            .Where(t => t.Status == TicketStatus.Resolved && t.ResolvedAt < resolvedBefore)
            .ToListAsync(cancellationToken);

        foreach (var ticket in tickets)
        {
            ticket.ChangeStatus(TicketStatus.Closed, now, "Closed automatically: no reply 3 days after it was resolved.");
            activity.LogSystem(ticket, ActivityAction.StatusChanged, nameof(TicketStatus.Resolved), nameof(TicketStatus.Closed));

            await notifications.NotifyAsync(ticket.CustomerId, NotificationType.StatusChanged,
                $"{ticket.DisplayNumber} was closed automatically.", ticket, sendEmail: false, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return tickets.Count;
    }

    /// <summary>The assigned agent and the manager of the ticket's team (without duplicates).</summary>
    private static IEnumerable<Guid> PeopleToWarn(Ticket ticket)
    {
        var people = new HashSet<Guid>();

        if (ticket.AssigneeId is not null) people.Add(ticket.AssigneeId.Value);
        if (ticket.Team?.ManagerId is not null) people.Add(ticket.Team.ManagerId.Value);

        return people;
    }
}
