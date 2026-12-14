using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TeamDesk.Infrastructure.Jobs;

/// <summary>
/// Base class for jobs that run again and again on a timer.
/// A job only has to say how often it runs (<see cref="Interval"/>) and what it does (<see cref="RunAsync"/>).
/// </summary>
public abstract class PeriodicJob(IServiceScopeFactory scopeFactory, ILogger logger) : BackgroundService
{
    protected abstract TimeSpan Interval { get; }

    /// <param name="services">Services of a fresh scope (its own DbContext) for this run.</param>
    protected abstract Task RunAsync(IServiceProvider services, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                // A BackgroundService lives as long as the app, but DbContext is "scoped",
                // so every run gets its own scope.
                using var scope = scopeFactory.CreateScope();
                await RunAsync(scope.ServiceProvider, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // A failing job must never crash the API. Log it and try again on the next tick.
                logger.LogError(ex, "Job {Job} failed", GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
