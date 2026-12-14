using TeamDesk.Domain.Enums;
using TeamDesk.Domain.Exceptions;

namespace TeamDesk.Domain.Rules;

/// <summary>
/// The allowed status changes of a ticket, in one place:
///
///   Open ──► InProgress ──► Resolved ──► Closed
///    ▲                         │
///    └──────── reopen ─────────┘
///
///   Open / InProgress ──► Closed   (manager closes a duplicate or spam)
/// </summary>
public static class TicketWorkflow
{
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedMoves = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress, TicketStatus.Closed],
        [TicketStatus.InProgress] = [TicketStatus.Resolved, TicketStatus.Closed],
        [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.Open],
        [TicketStatus.Closed] = []
    };

    public static bool CanMove(TicketStatus from, TicketStatus to) => AllowedMoves[from].Contains(to);

    public static void EnsureCanMove(TicketStatus from, TicketStatus to)
    {
        if (!CanMove(from, to))
        {
            throw new DomainException($"A ticket cannot move from {from} to {to}.");
        }
    }
}
