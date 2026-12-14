using System.Net;
using System.Net.Http.Headers;
using TeamDesk.Application.Comments;
using TeamDesk.Application.Tickets;
using TeamDesk.IntegrationTests.Infrastructure;

namespace TeamDesk.IntegrationTests.Tickets;

/// <summary>Who can see and change which ticket.</summary>
public class TicketAccessTests(TeamDeskApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Customer_cannot_see_another_customers_ticket()
    {
        var owner = await LoginAsAsync("customer@teamdesk.test");
        var stranger = await LoginAsAsync("customer2@teamdesk.test");
        var ticket = await CreateTicketAsync(owner);

        var response = await stranger.GetAsync($"/api/tickets/{ticket.Id}");

        // 404 and not 403: we do not even tell them the ticket exists.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Agent_from_another_team_cannot_see_the_ticket()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var billingAgent = await LoginAsAsync("billing@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        var response = await billingAgent.GetAsync($"/api/tickets/{ticket.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_assign_tickets()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        var response = await PostAsync(customer, $"/api/tickets/{ticket.Id}/assign", new AssignTicketRequest(null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_write_internal_notes()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        var response = await PostAsync(customer, $"/api/tickets/{ticket.Id}/comments", new AddCommentRequest("secret", IsInternal: true));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Upload_accepts_images_and_refuses_executables()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        var image = await UploadAsync(customer, ticket.Id, "screenshot.png", "image/png");
        var program = await UploadAsync(customer, ticket.Id, "virus.exe", "application/octet-stream");

        Assert.Equal(HttpStatusCode.Created, image.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, program.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid ticketId, string fileName, string contentType)
    {
        var file = new ByteArrayContent([1, 2, 3, 4]);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return client.PostAsync($"/api/tickets/{ticketId}/attachments", form);
    }

}
