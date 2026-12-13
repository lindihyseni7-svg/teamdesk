using TeamDesk.Application.Common.Security;
using TeamDesk.Domain.Enums;

namespace TeamDesk.UnitTests.Security;

public class RolePermissionsTests
{
    [Fact]
    public void Admin_HasEveryPermission()
    {
        Assert.All(Permissions.All, p => Assert.True(RolePermissions.Has(UserRole.Admin, p)));
    }

    [Theory]
    [InlineData(UserRole.Customer, Permissions.TicketsCreate, true)]
    [InlineData(UserRole.Customer, Permissions.CommentsInternal, false)]
    [InlineData(UserRole.Customer, Permissions.SlaView, false)]
    [InlineData(UserRole.Agent, Permissions.TicketsClaim, true)]
    [InlineData(UserRole.Agent, Permissions.TicketsAssign, false)]
    [InlineData(UserRole.Manager, Permissions.TicketsAssign, true)]
    [InlineData(UserRole.Manager, Permissions.UsersManage, false)]
    public void Has_ReturnsExpectedResult(UserRole role, string permission, bool expected)
    {
        Assert.Equal(expected, RolePermissions.Has(role, permission));
    }
}
