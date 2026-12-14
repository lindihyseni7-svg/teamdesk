using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TeamDesk.Services;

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

/// <summary>Every minute: escalate tickets that missed their SLA deadline.</summary>
public class SlaMonitorJob(IServiceScopeFactory scopeFactory, ILogger<SlaMonitorJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var escalated = await services.GetRequiredService<SlaMonitorService>().EscalateOverdueTicketsAsync(cancellationToken);
        if (escalated > 0)
        {
            logger.LogInformation("Escalated {Count} overdue tickets", escalated);
        }
    }
}

/// <summary>Every hour: close tickets that stayed resolved for 3 days.</summary>
public class AutoCloseJob(IServiceScopeFactory scopeFactory, ILogger<AutoCloseJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var closed = await services.GetRequiredService<SlaMonitorService>().AutoCloseResolvedTicketsAsync(cancellationToken);
        if (closed > 0)
        {
            logger.LogInformation("Closed {Count} resolved tickets automatically", closed);
        }
    }
}

/// <summary>
/// Every 30 seconds: send the emails waiting in the outbox.
/// A failed email is tried again on the next run, up to 5 times.
/// </summary>
public class EmailOutboxJob(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    private const int BatchSize = 20;

    protected override TimeSpan Interval => TimeSpan.FromSeconds(30);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var sender = services.GetRequiredService<EmailSender>();
        var clock = services.GetRequiredService<IClock>();

        var emails = await db.EmailOutbox
            .Where(e => e.Status == EmailStatus.Pending)
            .OrderBy(e => e.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var email in emails)
        {
            try
            {
                await sender.SendAsync(email.ToEmail, email.Subject, email.Body, cancellationToken);
                email.Status = EmailStatus.Sent;
                email.SentAt = clock.UtcNow;
            }
            catch (Exception ex)
            {
                email.Attempts++;
                email.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;

                if (email.Attempts >= EmailMessage.MaxAttempts)
                {
                    email.Status = EmailStatus.Failed;
                }

                logger.LogWarning("Email {EmailId} to {To} failed (attempt {Attempt})", email.Id, email.ToEmail, email.Attempts);
            }
        }

        if (emails.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Email outbox processed {Count} emails", emails.Count);
        }
    }
}
