using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Domain.Exceptions;
using TeamDesk.Domain.Rules;

namespace TeamDesk.UnitTests.Domain;

public class TicketWorkflowTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.InProgress)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Open)]
    [InlineData(TicketStatus.Open, TicketStatus.Closed)]
    public void CanMove_AllowedMoves_ReturnsTrue(TicketStatus from, TicketStatus to)
    {
        Assert.True(TicketWorkflow.CanMove(from, to));
    }

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.Resolved)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Open)]
    [InlineData(TicketStatus.Closed, TicketStatus.Open)]
    [InlineData(TicketStatus.Closed, TicketStatus.InProgress)]
    public void CanMove_ForbiddenMoves_ReturnsFalse(TicketStatus from, TicketStatus to)
    {
        Assert.False(TicketWorkflow.CanMove(from, to));
    }

    [Fact]
    public void ChangeStatus_ToResolved_SetsResolvedAt()
    {
        var ticket = new Ticket { Status = TicketStatus.InProgress };

        ticket.ChangeStatus(TicketStatus.Resolved, Now);

        Assert.Equal(Now, ticket.ResolvedAt);
    }

    [Fact]
    public void ChangeStatus_Reopen_ClearsResolvedAt()
    {
        var ticket = new Ticket { Status = TicketStatus.Resolved, ResolvedAt = Now };

        ticket.ChangeStatus(TicketStatus.Open, Now.AddHours(1));

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void ChangeStatus_FromClosed_Throws()
    {
        var ticket = new Ticket { Status = TicketStatus.Closed };

        Assert.Throws<DomainException>(() => ticket.ChangeStatus(TicketStatus.Open, Now));
    }

    [Fact]
    public void IsOverdue_OnlyForOpenTicketsPastTheirDeadline()
    {
        var open = new Ticket { Status = TicketStatus.Open, ResolutionDueAt = Now.AddMinutes(-1) };
        var resolved = new Ticket { Status = TicketStatus.Resolved, ResolutionDueAt = Now.AddMinutes(-1) };

        Assert.True(open.IsOverdue(Now));
        Assert.False(resolved.IsOverdue(Now));
    }
}
