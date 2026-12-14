using System.Security.Claims;

namespace TeamDesk.Common;

/// <summary>The user who sent the current request (read from the JWT by CurrentUser below).</summary>
public interface ICurrentUser
{
    Guid Id { get; }
    UserRole Role { get; }
    bool IsAuthenticated { get; }
}

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid Id => Guid.TryParse(Principal?.FindFirst("sub")?.Value, out var id)
        ? id
        : throw new InvalidOperationException("No authenticated user.");

    public UserRole Role => Enum.TryParse<UserRole>(Principal?.FindFirst("role")?.Value, out var role)
        ? role
        : throw new InvalidOperationException("No authenticated user.");
}
