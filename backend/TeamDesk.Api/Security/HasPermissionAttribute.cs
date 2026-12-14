using Microsoft.AspNetCore.Authorization;

namespace TeamDesk.Security;

/// <summary>Usage: <c>[HasPermission(Permissions.UsersManage)]</c>. Each permission is registered as a policy.</summary>
public class HasPermissionAttribute(string permission) : AuthorizeAttribute(policy: permission);
