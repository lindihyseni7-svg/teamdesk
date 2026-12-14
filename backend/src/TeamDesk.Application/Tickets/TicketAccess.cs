using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Tickets;

/// <summary>The signed-in user, with the team they belong to.</summary>
public record Viewer(Guid Id, UserRole Role, int? TeamId)
{
    public bool IsCustomer => Role == UserRole.Customer;
    public bool IsAgent => Role == UserRole.Agent;
    public bool IsManagerOrAdmin => Role is UserRole.Manager or UserRole.Admin;
}

/// <summary>
/// Answers "which tickets can this user see?". Used by tickets, comments and attachments,
/// so the rule lives in one place:
///   Customer → only their own tickets
///   Agent    → tickets of their team, or assigned to them
///   Manager / Admin → every ticket
/// </summary>
public class TicketAccess(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<Viewer> GetViewerAsync(CancellationToken cancellationToken)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.Id == currentUser.Id)
            .Select(u => new Viewer(u.Id, u.Role, u.TeamId))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new UnauthorizedException("User not found.");
    }

    public static IQueryable<Ticket> VisibleTo(IQueryable<Ticket> tickets, Viewer viewer)
    {
        return viewer.Role switch
        {
            UserRole.Customer => tickets.Where(t => t.CustomerId == viewer.Id),
            UserRole.Agent => tickets.Where(t => t.AssigneeId == viewer.Id || (t.TeamId != null && t.TeamId == viewer.TeamId)),
            _ => tickets
        };
    }

    /// <summary>
    /// Loads a ticket the user is allowed to see. Returns 404 (not 403) for other people's tickets,
    /// so nobody can find out which ticket ids exist.
    /// </summary>
    public async Task<Ticket> GetVisibleTicketAsync(Guid ticketId, Viewer viewer, CancellationToken cancellationToken)
    {
        return await VisibleTo(db.Tickets, viewer).FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException("Ticket not found.");
    }
}
