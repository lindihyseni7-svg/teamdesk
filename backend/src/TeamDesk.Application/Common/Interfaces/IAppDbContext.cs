using Microsoft.EntityFrameworkCore;
using TeamDesk.Domain.Entities;

namespace TeamDesk.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Team> Teams { get; }
    DbSet<Category> Categories { get; }
    DbSet<SlaPolicy> SlaPolicies { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<ActivityLog> ActivityLogs { get; }
    DbSet<Comment> Comments { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<EmailMessage> EmailOutbox { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
