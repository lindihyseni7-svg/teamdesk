using System.Net.Http.Json;
using System.Net;
using TeamDesk.Application.Categories;
using TeamDesk.Application.SlaPolicies;
using TeamDesk.IntegrationTests.Infrastructure;

namespace TeamDesk.IntegrationTests.Admin;

/// <summary>The permission system, checked on real endpoints.</summary>
public class AdminTests(TeamDeskApiFactory factory) : ApiTestBase(factory)
{
    [Theory]
    [InlineData("customer@teamdesk.test", HttpStatusCode.Forbidden)]
    [InlineData("agent@teamdesk.test", HttpStatusCode.Forbidden)]
    [InlineData("manager@teamdesk.test", HttpStatusCode.OK)]
    [InlineData("admin@teamdesk.test", HttpStatusCode.OK)]
    public async Task Only_managers_and_admins_can_list_users(string email, HttpStatusCode expected)
    {
        var client = await LoginAsAsync(email);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Only_admin_can_change_sla_policies()
    {
        var manager = await LoginAsAsync("manager@teamdesk.test");
        var admin = await LoginAsAsync("admin@teamdesk.test");
        var request = new UpdateSlaPolicyRequest(FirstResponseMinutes: 30, ResolutionMinutes: 240);

        var byManager = await manager.PutAsJsonAsync("/api/sla-policies/Urgent", request, Json);
        var byAdmin = await admin.PutAsJsonAsync("/api/sla-policies/Urgent", request, Json);

        Assert.Equal(HttpStatusCode.Forbidden, byManager.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
    }

    [Fact]
    public async Task Admin_creates_a_category_and_duplicate_names_return_409()
    {
        var admin = await LoginAsAsync("admin@teamdesk.test");
        var name = $"Category {Guid.NewGuid():N}"[..20];

        var first = await PostAsync(admin, "/api/categories", new SaveCategoryRequest(name, DefaultTeamId: null));
        var second = await PostAsync(admin, "/api/categories", new SaveCategoryRequest(name, DefaultTeamId: null));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Dashboard_overview_is_for_managers_only()
    {
        var agent = await LoginAsAsync("agent@teamdesk.test");
        var manager = await LoginAsAsync("manager@teamdesk.test");

        Assert.Equal(HttpStatusCode.Forbidden, (await agent.GetAsync("/api/dashboard/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/dashboard/overview")).StatusCode);
    }
}
