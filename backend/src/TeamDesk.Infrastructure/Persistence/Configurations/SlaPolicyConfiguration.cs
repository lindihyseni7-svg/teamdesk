using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Infrastructure.Persistence.Configurations;

public class SlaPolicyConfiguration : IEntityTypeConfiguration<SlaPolicy>
{
    public void Configure(EntityTypeBuilder<SlaPolicy> builder)
    {
        builder.Property(s => s.Priority).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(s => s.Priority).IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sla_policies_first_response_positive", "first_response_minutes > 0");
            t.HasCheckConstraint("ck_sla_policies_resolution_after_first_response", "resolution_minutes >= first_response_minutes");
        });

        // Default targets. Admins can change them later from the API.
        builder.HasData(
            new SlaPolicy { Id = 1, Priority = TicketPriority.Low, FirstResponseMinutes = 24 * 60, ResolutionMinutes = 7 * 24 * 60 },
            new SlaPolicy { Id = 2, Priority = TicketPriority.Medium, FirstResponseMinutes = 8 * 60, ResolutionMinutes = 3 * 24 * 60 },
            new SlaPolicy { Id = 3, Priority = TicketPriority.High, FirstResponseMinutes = 4 * 60, ResolutionMinutes = 24 * 60 },
            new SlaPolicy { Id = 4, Priority = TicketPriority.Urgent, FirstResponseMinutes = 60, ResolutionMinutes = 8 * 60 });
    }
}
