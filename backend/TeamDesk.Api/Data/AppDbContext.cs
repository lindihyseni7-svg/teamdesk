using Microsoft.EntityFrameworkCore;

namespace TeamDesk.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailMessage> EmailOutbox => Set<EmailMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The counter for ticket numbers (used by Ticket.Number below).
        modelBuilder.HasSequence<int>("ticket_numbers").StartsAt(1000);

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();

            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            entity.Property(u => u.CreatedAt).HasDefaultValueSql("now()");

            entity.Ignore(u => u.IsStaff);

            entity.HasOne(u => u.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(u => u.TeamId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(t => t.TokenHash).IsUnique();

            entity.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.Property(t => t.Name).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(500);
            entity.Property(t => t.CreatedAt).HasDefaultValueSql("now()");

            entity.HasIndex(t => t.Name).IsUnique();

            entity.HasOne(t => t.Manager)
                .WithMany()
                .HasForeignKey(t => t.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(c => c.Name).IsUnique();

            entity.HasOne(c => c.DefaultTeam)
                .WithMany(t => t.Categories)
                .HasForeignKey(c => c.DefaultTeamId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SlaPolicy>(entity =>
        {
            entity.Property(s => s.Priority).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(s => s.Priority).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("ck_sla_policies_first_response_positive", "first_response_minutes > 0");
                t.HasCheckConstraint("ck_sla_policies_resolution_after_first_response", "resolution_minutes >= first_response_minutes");
            });

            // Default targets. Admins can change them later from the API.
            entity.HasData(
                new SlaPolicy { Id = 1, Priority = TicketPriority.Low, FirstResponseMinutes = 24 * 60, ResolutionMinutes = 7 * 24 * 60 },
                new SlaPolicy { Id = 2, Priority = TicketPriority.Medium, FirstResponseMinutes = 8 * 60, ResolutionMinutes = 3 * 24 * 60 },
                new SlaPolicy { Id = 3, Priority = TicketPriority.High, FirstResponseMinutes = 4 * 60, ResolutionMinutes = 24 * 60 },
                new SlaPolicy { Id = 4, Priority = TicketPriority.Urgent, FirstResponseMinutes = 60, ResolutionMinutes = 8 * 60 });
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            // TD-1000, TD-1001, ... A sequence is safe even when two tickets are created at the same moment.
            entity.Property(t => t.Number).HasDefaultValueSql("nextval('ticket_numbers')");
            entity.HasIndex(t => t.Number).IsUnique();

            entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(5000).IsRequired();
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            entity.Property(t => t.CloseReason).HasMaxLength(500);

            // Maps to PostgreSQL's hidden xmin column, which changes on every update.
            entity.Property(t => t.Version).IsRowVersion();

            entity.Ignore(t => t.DisplayNumber);
            entity.Ignore(t => t.IsOpen);

            entity.HasOne(t => t.Category).WithMany().HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.Customer).WithMany().HasForeignKey(t => t.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(t => t.Team).WithMany().HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.SetNull);

            // Indexes for the most common filters in the ticket list and the SLA job.
            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.CreatedAt);
            entity.HasIndex(t => t.ResolutionDueAt);
        });

        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.Property(a => a.Action).HasConversion<string>().HasMaxLength(30);
            entity.Property(a => a.OldValue).HasMaxLength(500);
            entity.Property(a => a.NewValue).HasMaxLength(500);

            entity.HasOne(a => a.Ticket).WithMany().HasForeignKey(a => a.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Actor).WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(a => a.CreatedAt);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.Property(c => c.Body).HasMaxLength(5000).IsRequired();

            entity.HasOne(c => c.Ticket).WithMany().HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => new { c.TicketId, c.CreatedAt });
        });

        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.Property(a => a.FileName).HasMaxLength(255).IsRequired();
            entity.Property(a => a.StoragePath).HasMaxLength(500).IsRequired();
            entity.Property(a => a.ContentType).HasMaxLength(100).IsRequired();

            entity.HasOne(a => a.Ticket).WithMany().HasForeignKey(a => a.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Comment).WithMany(c => c.Attachments).HasForeignKey(a => a.CommentId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(a => a.UploadedBy).WithMany().HasForeignKey(a => a.UploadedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(n => n.Type).HasConversion<string>().HasMaxLength(30);
            entity.Property(n => n.Message).HasMaxLength(500).IsRequired();

            entity.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(n => n.Ticket).WithMany().HasForeignKey(n => n.TicketId).OnDelete(DeleteBehavior.Cascade);

            // The bell asks "how many unread do I have?" every 30 seconds, so this index matters.
            entity.HasIndex(n => new { n.UserId, n.IsRead });
        });

        modelBuilder.Entity<EmailMessage>(entity =>
        {
            entity.ToTable("email_outbox");

            entity.Property(e => e.ToEmail).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Subject).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Body).HasMaxLength(10000).IsRequired();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.LastError).HasMaxLength(1000);

            entity.HasIndex(e => new { e.Status, e.CreatedAt });
        });
    }
}
