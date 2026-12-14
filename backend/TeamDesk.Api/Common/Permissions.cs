using Microsoft.AspNetCore.Authorization;
using static TeamDesk.Common.Permissions;

namespace TeamDesk.Common;

/// <summary>
/// Everything a user can do is described by a permission. Controllers ask for permissions,
/// never for roles, so changing who can do what only touches <see cref="RolePermissions"/>.
/// </summary>
public static class Permissions
{
    public const string TicketsCreate = "tickets.create";
    public const string TicketsViewAll = "tickets.view.all";
    public const string TicketsViewTeam = "tickets.view.team";
    public const string TicketsClaim = "tickets.claim";
    public const string TicketsAssign = "tickets.assign";
    public const string TicketsManage = "tickets.manage";
    public const string CommentsInternal = "comments.internal";
    public const string ActivityView = "activity.view";
    public const string ActivityViewAll = "activity.view.all";
    public const string UsersView = "users.view";
    public const string UsersManage = "users.manage";
    public const string TeamsView = "teams.view";
    public const string TeamsManage = "teams.manage";
    public const string TeamMembersManage = "teams.members.manage";
    public const string CategoriesManage = "categories.manage";
    public const string SlaView = "sla.view";
    public const string SlaManage = "sla.manage";
    public const string DashboardOverview = "dashboard.overview";

    public static IReadOnlyList<string> All { get; } = typeof(Permissions)
        .GetFields()
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToList();
}

public static class RolePermissions
{
    private static readonly IReadOnlyDictionary<UserRole, HashSet<string>> Map = new Dictionary<UserRole, HashSet<string>>
    {
        [UserRole.Customer] = [TicketsCreate],

        [UserRole.Agent] =
        [
            TicketsCreate, TicketsViewTeam, TicketsClaim, CommentsInternal,
            ActivityView, TeamsView, SlaView
        ],

        [UserRole.Manager] =
        [
            TicketsViewAll, TicketsViewTeam, TicketsAssign, TicketsManage, CommentsInternal,
            ActivityView, UsersView, TeamsView, TeamMembersManage, SlaView, DashboardOverview
        ],

        [UserRole.Admin] = [.. Permissions.All]
    };

    public static bool Has(UserRole role, string permission) =>
        Map.TryGetValue(role, out var permissions) && permissions.Contains(permission);

    public static IReadOnlyCollection<string> For(UserRole role) =>
        Map.TryGetValue(role, out var permissions) ? permissions : [];
}

/// <summary>Usage: <c>[HasPermission(Permissions.UsersManage)]</c>. Each permission is registered as a policy.</summary>
public class HasPermissionAttribute(string permission) : AuthorizeAttribute(policy: permission);
