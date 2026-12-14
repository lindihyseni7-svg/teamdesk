using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TeamDesk.Application.Auth;
using TeamDesk.IntegrationTests.Infrastructure;

namespace TeamDesk.IntegrationTests.Auth;

public class AuthTests(TeamDeskApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_check_says_the_database_is_ok()
    {
        var response = await AnonymousClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var response = await AnonymousClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("agent@teamdesk.test", "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Protected_endpoint_without_token_returns_401()
    {
        var response = await AnonymousClient().GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_the_user_with_role_permissions()
    {
        var client = await LoginAsAsync("manager@teamdesk.test");

        var me = await ReadAsync<CurrentUserDto>(await client.GetAsync("/api/auth/me"));

        Assert.Equal("Manager", me.Role.ToString());
        Assert.Contains("tickets.assign", me.Permissions);
        Assert.DoesNotContain("users.manage", me.Permissions);
    }

    [Fact]
    public async Task Register_creates_a_customer_and_invalid_data_returns_400()
    {
        var client = AnonymousClient();
        var email = $"new-{Guid.NewGuid():N}@example.com";

        var ok = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("New Customer", email, "Secret123"));
        var invalid = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("", "not-an-email", "short"));

        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        Assert.Equal("Customer", (await ReadAsync<AuthResponse>(ok)).User.Role.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_rotates_and_reusing_an_old_one_signs_out_everywhere()
    {
        // Handle the cookie by hand here, so we can send an OLD cookie on purpose.
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("customer@teamdesk.test", Password));
        var firstCookie = RefreshCookieFrom(login);

        var refresh = await SendRefreshAsync(client, firstCookie);
        var secondCookie = RefreshCookieFrom(refresh);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.NotEqual(firstCookie, secondCookie); // a new token every time

        // Someone uses the old token again (maybe it was stolen) → refused,
        // and the new token is revoked too, so the user must log in again.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendRefreshAsync(client, firstCookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendRefreshAsync(client, secondCookie)).StatusCode);
    }

    private static string RefreshCookieFrom(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("td_refresh=")).Split(';')[0];

    private static Task<HttpResponseMessage> SendRefreshAsync(HttpClient client, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", cookie);
        return client.SendAsync(request);
    }
}
