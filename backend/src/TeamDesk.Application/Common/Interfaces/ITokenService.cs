using TeamDesk.Domain.Entities;

namespace TeamDesk.Application.Common.Interfaces;

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);
    string GenerateRefreshToken();
    string HashRefreshToken(string token);
    TimeSpan RefreshTokenLifetime { get; }
}

public record AccessToken(string Token, DateTime ExpiresAt);
