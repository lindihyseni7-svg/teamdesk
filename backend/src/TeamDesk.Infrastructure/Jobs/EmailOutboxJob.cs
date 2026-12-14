using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
public class EmailOutboxJob(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxJob> logger)
    : PeriodicJob(scopeFactory, logger)
{
    private const int BatchSize = 20;

    protected override TimeSpan Interval => TimeSpan.FromSeconds(30);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var sender = services.GetRequiredService<IEmailSender>();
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
