using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;

namespace TeamDesk.Infrastructure.Jobs;

/// <summary>
/// Every 30 seconds: send the emails waiting in the outbox.
/// A failed email is tried again on the next run, up to 5 times.
/// </summary>
public class EmailOutboxJob(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await SendPendingEmailsAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // A job must never crash the whole API. Log it and try again next time.
                logger.LogError(ex, "Email outbox job failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task SendPendingEmailsAsync(CancellationToken cancellationToken)
    {
        // A BackgroundService lives for the whole app, but DbContext is "scoped",
        // so every run creates its own scope (its own DbContext).
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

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
