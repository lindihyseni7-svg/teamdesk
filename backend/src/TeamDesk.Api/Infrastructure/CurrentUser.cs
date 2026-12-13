using System.Security.Claims;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Api.Infrastructure;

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
