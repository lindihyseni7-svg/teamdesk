using TeamDesk.Application.Common.Models;

namespace TeamDesk.Application.Tickets;

public interface ITicketService
{
    Task<PagedResult<TicketListItemDto>> GetAllAsync(TicketQuery query, CancellationToken cancellationToken);
    Task<TicketDetailsDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<TicketDetailsDto> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken);
    Task<TicketDetailsDto> UpdateAsync(Guid id, UpdateTicketRequest request, CancellationToken cancellationToken);
    Task<TicketDetailsDto> ChangeStatusAsync(Guid id, ChangeTicketStatusRequest request, CancellationToken cancellationToken);
    Task<TicketDetailsDto> ChangePriorityAsync(Guid id, ChangeTicketPriorityRequest request, CancellationToken cancellationToken);
    Task<TicketDetailsDto> ClaimAsync(Guid id, CancellationToken cancellationToken);
    Task<TicketDetailsDto> AssignAsync(Guid id, AssignTicketRequest request, CancellationToken cancellationToken);
}
