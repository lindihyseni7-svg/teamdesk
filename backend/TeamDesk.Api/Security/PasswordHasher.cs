using Microsoft.AspNetCore.Identity;
using IAppPasswordHasher = TeamDesk.Common.IPasswordHasher;

namespace TeamDesk.Security;

/// <summary>Uses the ASP.NET Core Identity hasher (PBKDF2 with salt) without the rest of Identity.</summary>
public class PasswordHasher : IAppPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
