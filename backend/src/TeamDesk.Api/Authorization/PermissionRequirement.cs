using Microsoft.AspNetCore.Authorization;

namespace TeamDesk.Api.Authorization;

public record PermissionRequirement(string Permission) : IAuthorizationRequirement;
