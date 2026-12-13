using Microsoft.EntityFrameworkCore;
using TeamDesk.Domain.Entities;

namespace TeamDesk.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Team> Teams { get; }
    DbSet<Category> Categories { get; }
    DbSet<SlaPolicy> SlaPolicies { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
