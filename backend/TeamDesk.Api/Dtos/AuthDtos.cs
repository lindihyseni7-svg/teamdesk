using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

public record RegisterRequest(
    [Required, MaxLength(100)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, RegularExpression(PasswordRule.Pattern, ErrorMessage = PasswordRule.Message)] string Password);

public record LoginRequest([Required] string Email, [Required] string Password);

public record UpdateProfileRequest([Required, MaxLength(100)] string FullName);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, RegularExpression(PasswordRule.Pattern, ErrorMessage = PasswordRule.Message)] string NewPassword);

/// <summary>At least 8 characters, with an uppercase letter, a lowercase letter and a digit.</summary>
public static class PasswordRule
{
    public const string Pattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,100}$";
    public const string Message = "Password needs 8+ characters, an uppercase letter, a lowercase letter and a digit.";
}

public record CurrentUserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    int? TeamId,
    IReadOnlyCollection<string> Permissions);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, CurrentUserDto User);

/// <summary>Result of a successful login or refresh. The refresh token goes into a cookie, not the JSON body.</summary>
public record AuthResult(AuthResponse Response, string RefreshToken, DateTime RefreshTokenExpiresAt);
