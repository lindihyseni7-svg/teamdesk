using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Users;

public record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    bool IsActive,
    int? TeamId,
    string? TeamName,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public record UserQuery(UserRole? Role = null, int? TeamId = null, bool? IsActive = null, string? Search = null,
    int Page = 1, int PageSize = 20) : PageQuery(Page, PageSize);

public record CreateUserRequest(string FullName, string Email, string Password, UserRole Role, int? TeamId);

public record UpdateUserRequest(string FullName, int? TeamId);

public record ChangeRoleRequest(UserRole Role);

public record ChangeStatusRequest(bool IsActive);
