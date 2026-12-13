using Microsoft.AspNetCore.Authorization;
using TeamDesk.Application.Common.Security;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Api.Authorization;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var roleClaim = context.User.FindFirst("role")?.Value;

        if (Enum.TryParse<UserRole>(roleClaim, out var role) && RolePermissions.Has(role, requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
