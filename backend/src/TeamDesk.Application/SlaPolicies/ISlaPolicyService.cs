using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.SlaPolicies;

public interface ISlaPolicyService
{
    Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<SlaPolicyDto> UpdateAsync(TicketPriority priority, UpdateSlaPolicyRequest request, CancellationToken cancellationToken);
}
