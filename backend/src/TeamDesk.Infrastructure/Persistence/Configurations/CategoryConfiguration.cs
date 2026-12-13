using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamDesk.Domain.Entities;

namespace TeamDesk.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(c => c.Name).IsUnique();

        builder.HasOne(c => c.DefaultTeam)
            .WithMany(t => t.Categories)
            .HasForeignKey(c => c.DefaultTeamId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
