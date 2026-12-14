using Microsoft.AspNetCore.Identity;

namespace TeamDesk.Services;

/// <summary>Uses the ASP.NET Core Identity hasher (PBKDF2 with salt) without the rest of Identity.</summary>
public class PasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
