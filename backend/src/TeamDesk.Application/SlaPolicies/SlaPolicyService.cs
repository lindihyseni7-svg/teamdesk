using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.SlaPolicies;

public class SlaPolicyService(IAppDbContext db, IValidator<UpdateSlaPolicyRequest> validator) : ISlaPolicyService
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
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var policy = await db.SlaPolicies.FirstOrDefaultAsync(s => s.Priority == priority, cancellationToken)
            ?? throw new NotFoundException("SLA policy not found.");

        policy.FirstResponseMinutes = request.FirstResponseMinutes;
        policy.ResolutionMinutes = request.ResolutionMinutes;
        await db.SaveChangesAsync(cancellationToken);

        return new SlaPolicyDto(policy.Priority.ToString(), policy.FirstResponseMinutes, policy.ResolutionMinutes);
    }
}
