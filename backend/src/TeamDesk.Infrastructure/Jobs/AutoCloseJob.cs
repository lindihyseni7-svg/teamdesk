using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TeamDesk.Application.Sla;

namespace TeamDesk.Infrastructure.Jobs;

/// <summary>Every hour: close tickets that stayed resolved for 3 days.</summary>
public class AutoCloseJob(IServiceScopeFactory scopeFactory, ILogger<AutoCloseJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var closed = await services.GetRequiredService<ISlaMonitorService>().AutoCloseResolvedTicketsAsync(cancellationToken);
        if (closed > 0)
        {
            logger.LogInformation("Closed {Count} resolved tickets automatically", closed);
        }
    }
}
