using TeamDesk.Application.Common.Models;

namespace TeamDesk.Application.Users;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetAllAsync(UserQuery query, CancellationToken cancellationToken);
    Task<UserDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken);
    Task<UserDto> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken);
    Task<UserDto> ChangeStatusAsync(Guid id, ChangeStatusRequest request, CancellationToken cancellationToken);
}
