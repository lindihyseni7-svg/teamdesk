using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamDesk.Domain.Entities;

namespace TeamDesk.Infrastructure.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public const string NumberSequence = "ticket_numbers";

    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        // TD-1000, TD-1001, ... A sequence is safe even when two tickets are created at the same moment.
        builder.Property(t => t.Number).HasDefaultValueSql($"nextval('{NumberSequence}')");
        builder.HasIndex(t => t.Number).IsUnique();

        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(5000).IsRequired();
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.CloseReason).HasMaxLength(500);

        // Maps to PostgreSQL's hidden xmin column, which changes on every update.
        builder.Property(t => t.Version).IsRowVersion();

        builder.Ignore(t => t.DisplayNumber);
        builder.Ignore(t => t.IsOpen);

        builder.HasOne(t => t.Category).WithMany().HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Customer).WithMany().HasForeignKey(t => t.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(t => t.Team).WithMany().HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.SetNull);

        // Indexes for the most common filters in the ticket list and the SLA job.
        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => t.CreatedAt);
        builder.HasIndex(t => t.ResolutionDueAt);
    }
}
