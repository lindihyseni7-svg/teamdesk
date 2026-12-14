
namespace TeamDesk.Services;

public interface ISlaPolicyService
{
    Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<SlaPolicyDto> UpdateAsync(TicketPriority priority, UpdateSlaPolicyRequest request, CancellationToken cancellationToken);
}
