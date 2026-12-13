using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Interfaces;

namespace TeamDesk.Application.SlaPolicies;

public class SlaPolicyService(IAppDbContext db) : ISlaPolicyService
{
    public async Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var policies = await db.SlaPolicies
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Priority is stored as text, so sorting happens in memory by the enum value (Low → Urgent).
        return policies
            .OrderBy(s => s.Priority)
            .Select(s => new SlaPolicyDto(s.Priority.ToString(), s.FirstResponseMinutes, s.ResolutionMinutes))
            .ToList();
    }
}
