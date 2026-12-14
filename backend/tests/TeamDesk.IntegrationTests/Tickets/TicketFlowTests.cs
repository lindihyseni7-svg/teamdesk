using System.Net;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Comments;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Enums;
using TeamDesk.IntegrationTests.Infrastructure;

namespace TeamDesk.IntegrationTests.Tickets;

/// <summary>The whole life of a ticket, through the real API and database.</summary>
public class TicketFlowTests(TeamDeskApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Ticket_goes_from_customer_to_agent_and_back_to_closed()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var agent = await LoginAsAsync("agent@teamdesk.test");

        // 1. The customer opens a ticket. It gets a number and goes to the right team.
        var ticket = await CreateTicketAsync(customer, "Cannot export report");
        Assert.StartsWith("TD-", ticket.Number);
        Assert.Equal("Technical Support", ticket.TeamName);

        // 2. An agent of that team claims it and starts working.
        ticket = await ReadAsync<TicketDetailsDto>(await agent.PostAsync($"/api/tickets/{ticket.Id}/claim", null));
        Assert.Equal("Dren Berisha", ticket.AssigneeName);

        ticket = await ChangeStatusAsync(agent, ticket.Id, TicketStatus.InProgress);
        Assert.Equal("InProgress", ticket.Status);

        // 3. The agent writes an internal note and a public reply.
        await PostAsync(agent, $"/api/tickets/{ticket.Id}/comments", new AddCommentRequest("Probably the new export library.", IsInternal: true));
        await PostAsync(agent, $"/api/tickets/{ticket.Id}/comments", new AddCommentRequest("Fixed, please try again."));

        // 4. Resolved by the agent, closed by the customer.
        await ChangeStatusAsync(agent, ticket.Id, TicketStatus.Resolved);
        ticket = await ChangeStatusAsync(customer, ticket.Id, TicketStatus.Closed);
        Assert.Equal("Closed", ticket.Status);
        Assert.NotNull(ticket.ClosedAt);
        Assert.NotNull(ticket.FirstRespondedAt);

        // The customer saw only the public reply.
        var customerComments = await ReadAsync<List<CommentDto>>(await customer.GetAsync($"/api/tickets/{ticket.Id}/comments"));
        Assert.Single(customerComments);

        // Every step is in the activity log.
        var activity = await ReadAsync<List<ActivityDto>>(await agent.GetAsync($"/api/tickets/{ticket.Id}/activity"));
        Assert.Contains(activity, a => a.Action == "Created");
        Assert.Contains(activity, a => a.Action == "Assigned");
        Assert.Equal(3, activity.Count(a => a.Action == "StatusChanged"));
    }

    [Fact]
    public async Task Moves_that_the_workflow_does_not_allow_return_409()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var manager = await LoginAsAsync("manager@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        // Open → Resolved skips "In progress".
        var response = await PatchAsync(manager, $"/api/tickets/{ticket.Id}/status", new ChangeTicketStatusRequest(TicketStatus.Resolved));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Manager_must_give_a_reason_to_close_an_unresolved_ticket()
    {
        var customer = await LoginAsAsync("customer@teamdesk.test");
        var manager = await LoginAsAsync("manager@teamdesk.test");
        var ticket = await CreateTicketAsync(customer);

        var withoutReason = await PatchAsync(manager, $"/api/tickets/{ticket.Id}/status", new ChangeTicketStatusRequest(TicketStatus.Closed));
        var withReason = await PatchAsync(manager, $"/api/tickets/{ticket.Id}/status", new ChangeTicketStatusRequest(TicketStatus.Closed, "Duplicate"));

        Assert.Equal(HttpStatusCode.Conflict, withoutReason.StatusCode);
        Assert.Equal("Duplicate", (await ReadAsync<TicketDetailsDto>(withReason)).CloseReason);
    }


    private static async Task<TicketDetailsDto> ChangeStatusAsync(HttpClient client, Guid ticketId, TicketStatus status)
    {
        var response = await PatchAsync(client, $"/api/tickets/{ticketId}/status", new ChangeTicketStatusRequest(status));
        response.EnsureSuccessStatusCode();
        return await ReadAsync<TicketDetailsDto>(response);
    }
}
