using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TeamDesk.Application.Sla;

namespace TeamDesk.Infrastructure.Jobs;

/// <summary>Every minute: escalate tickets that missed their SLA deadline.</summary>
public class SlaMonitorJob(IServiceScopeFactory scopeFactory, ILogger<SlaMonitorJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var escalated = await services.GetRequiredService<ISlaMonitorService>().EscalateOverdueTicketsAsync(cancellationToken);
        if (escalated > 0)
        {
            logger.LogInformation("Escalated {Count} overdue tickets", escalated);
        }
    }
}
