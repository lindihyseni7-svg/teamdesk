using Microsoft.EntityFrameworkCore;

namespace TeamDesk.Services;

public class SlaPolicyService(AppDbContext db)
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

    /// <summary>New targets apply to tickets created from now on. Existing tickets keep their due dates.</summary>
    public async Task<SlaPolicyDto> UpdateAsync(TicketPriority priority, UpdateSlaPolicyRequest request, CancellationToken cancellationToken)
    {
        if (request.ResolutionMinutes < request.FirstResponseMinutes)
        {
            throw new BadRequestException("Resolution time cannot be shorter than the first response time.");
        }

        var policy = await db.SlaPolicies.FirstOrDefaultAsync(s => s.Priority == priority, cancellationToken)
            ?? throw new NotFoundException("SLA policy not found.");

        policy.FirstResponseMinutes = request.FirstResponseMinutes;
        policy.ResolutionMinutes = request.ResolutionMinutes;
        await db.SaveChangesAsync(cancellationToken);

        return new SlaPolicyDto(policy.Priority.ToString(), policy.FirstResponseMinutes, policy.ResolutionMinutes);
    }
}
