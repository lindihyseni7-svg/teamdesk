using TeamDesk.Domain.Enums;
using static TeamDesk.Application.Common.Security.Permissions;

namespace TeamDesk.Application.Common.Security;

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
