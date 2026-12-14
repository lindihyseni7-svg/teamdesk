using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Tickets;

/// <summary>
/// Who may move a ticket to which status. The workflow (which moves exist at all)
/// is in Domain/Rules/TicketWorkflow.cs; this class only decides WHO may do them.
/// </summary>
public static class TicketPermissions
{
    public static void EnsureCanChangeStatus(Viewer viewer, Ticket ticket, TicketStatus newStatus)
    {
        if (viewer.IsManagerOrAdmin)
        {
            return; // managers and admins may make every allowed move
        }

        if (viewer.IsCustomer)
        {
            // A customer confirms the fix (close) or says it is not fixed (reopen).
            var confirmsOrReopens = ticket.Status == TicketStatus.Resolved
                && newStatus is TicketStatus.Closed or TicketStatus.Open;

            if (!confirmsOrReopens)
            {
                throw new ForbiddenException("You can only close or reopen a resolved ticket.");
            }

            return;
        }

        // Agents work only on tickets assigned to them, and cannot close unresolved tickets.
        if (ticket.AssigneeId != viewer.Id)
        {
            throw new ForbiddenException("Only the assigned agent can change the status of this ticket.");
        }

        if (newStatus == TicketStatus.Closed && ticket.IsOpen)
        {
            throw new ForbiddenException("Only a manager can close a ticket that was not resolved.");
        }
    }
}
