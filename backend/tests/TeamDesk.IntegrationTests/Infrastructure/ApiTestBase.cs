using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using TeamDesk.Application.Auth;
using TeamDesk.Application.Categories;
using TeamDesk.Application.Tickets;

namespace TeamDesk.IntegrationTests.Infrastructure;

/// <summary>Helpers every integration test uses: log in as a demo user and read JSON.</summary>
[Collection("api")]
public abstract class ApiTestBase(TeamDeskApiFactory factory)
{
    public const string Password = "Demo123!";

    protected TeamDeskApiFactory Factory { get; } = factory;

    // Same JSON settings as the API: camelCase names and enums as strings ("InProgress").
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>A client without a token. https, so the browser-like cookie handling sends the Secure refresh cookie.</summary>
    protected HttpClient AnonymousClient() =>
        Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <summary>A client that is logged in as the given demo user.</summary>
    protected async Task<HttpClient> LoginAsAsync(string email)
    {
        var client = AnonymousClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();

        var session = await ReadAsync<AuthResponse>(response);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return client;
    }

    /// <summary>
    /// Opens a ticket in "Technical issue", the seeded category that goes to the Technical Support team.
    /// (We look the id up by name, because ids depend on the insert order.)
    /// </summary>
    protected static async Task<TicketDetailsDto> CreateTicketAsync(HttpClient customer, string title = "Test ticket")
    {
        var categories = await ReadAsync<List<CategoryDto>>(await customer.GetAsync("/api/categories"));
        var technicalIssue = categories.Single(c => c.Name == "Technical issue").Id;

        var response = await PostAsync(customer, "/api/tickets",
            new CreateTicketRequest(title, "Something is broken.", technicalIssue));
        response.EnsureSuccessStatusCode();
        return await ReadAsync<TicketDetailsDto>(response);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static Task<HttpResponseMessage> PostAsync<T>(HttpClient client, string url, T body) =>
        client.PostAsJsonAsync(url, body, Json);

    protected static Task<HttpResponseMessage> PatchAsync<T>(HttpClient client, string url, T body) =>
        client.PatchAsJsonAsync(url, body, Json);
}
