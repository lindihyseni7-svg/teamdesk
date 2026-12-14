using Microsoft.AspNetCore.Authorization;

namespace TeamDesk.Security;

public record PermissionRequirement(string Permission) : IAuthorizationRequirement;
