namespace TeamDesk.Application.Auth;

public record RegisterRequest(string FullName, string Email, string Password);

public record LoginRequest(string Email, string Password);

public record UpdateProfileRequest(string FullName);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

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
