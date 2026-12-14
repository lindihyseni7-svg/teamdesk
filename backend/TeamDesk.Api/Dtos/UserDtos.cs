using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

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

public record CreateUserRequest(
    [Required, MaxLength(100)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, RegularExpression(PasswordRule.Pattern, ErrorMessage = PasswordRule.Message)] string Password,
    UserRole Role,
    int? TeamId);

public record UpdateUserRequest([Required, MaxLength(100)] string FullName, int? TeamId);

public record ChangeRoleRequest(UserRole Role);

public record ChangeStatusRequest(bool IsActive);
