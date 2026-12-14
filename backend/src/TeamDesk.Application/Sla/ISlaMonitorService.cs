namespace TeamDesk.Application.Sla;

public interface ISlaMonitorService
{
    /// <summary>Marks overdue tickets as escalated and warns the agent and the team manager.</summary>
    /// <returns>How many tickets were escalated.</returns>
    Task<int> EscalateOverdueTicketsAsync(CancellationToken cancellationToken);

    /// <summary>Closes tickets that stayed "Resolved" for 3 days without an answer from the customer.</summary>
    /// <returns>How many tickets were closed.</returns>
    Task<int> AutoCloseResolvedTicketsAsync(CancellationToken cancellationToken);
}
