using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Sla;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Sla;

public class SlaMonitorServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly SlaMonitorService _sut;

    private readonly User _customer;
    private readonly User _agent;
    private readonly User _manager;
    private readonly Team _team;
    private readonly Category _category;

    public SlaMonitorServiceTests()
    {
        _customer = NewUser(UserRole.Customer);
        _agent = NewUser(UserRole.Agent);
        _manager = NewUser(UserRole.Manager);
        _team = new Team { Name = "Support", Manager = _manager };
        _category = new Category { Name = "Technical", DefaultTeam = _team };
        _db.AddRange(_customer, _agent, _manager, _team, _category);
        _db.SaveChanges();

        var currentUser = new FakeCurrentUser();
        _sut = new SlaMonitorService(_db, new ActivityService(_db, currentUser, _clock),
            TestServices.Notifications(_db, currentUser, _clock), _clock);
    }

    [Fact]
    public async Task Escalate_OverdueTicket_IsEscalatedAndPeopleAreWarned()
    {
        var ticket = AddTicket(TicketStatus.InProgress, resolutionDueAt: _clock.UtcNow.AddMinutes(-5));

        var count = await _sut.EscalateOverdueTicketsAsync(default);

        Assert.Equal(1, count);
        Assert.True(ticket.IsEscalated);
        Assert.Equal(2, await _db.Notifications.CountAsync()); // agent + manager
        Assert.Equal(2, await _db.EmailOutbox.CountAsync());
        Assert.Null((await _db.ActivityLogs.SingleAsync()).ActorId); // done by the system
    }

    [Fact]
    public async Task Escalate_MissedFirstResponse_IsEscalated()
    {
        var ticket = AddTicket(TicketStatus.Open, resolutionDueAt: _clock.UtcNow.AddDays(1),
            firstResponseDueAt: _clock.UtcNow.AddMinutes(-1));

        await _sut.EscalateOverdueTicketsAsync(default);

        Assert.True(ticket.IsEscalated);
    }

    [Fact]
    public async Task Escalate_IgnoresTicketsOnTimeResolvedOrAlreadyEscalated()
    {
        AddTicket(TicketStatus.Open, resolutionDueAt: _clock.UtcNow.AddHours(1));
        AddTicket(TicketStatus.Resolved, resolutionDueAt: _clock.UtcNow.AddHours(-1));
        var escalated = AddTicket(TicketStatus.Open, resolutionDueAt: _clock.UtcNow.AddHours(-1));
        escalated.IsEscalated = true;
        await _db.SaveChangesAsync();

        Assert.Equal(0, await _sut.EscalateOverdueTicketsAsync(default));
    }

    [Fact]
    public async Task AutoClose_ClosesOnlyTicketsResolvedMoreThanThreeDaysAgo()
    {
        var old = AddTicket(TicketStatus.Resolved, _clock.UtcNow, resolvedAt: _clock.UtcNow.AddDays(-4));
        var recent = AddTicket(TicketStatus.Resolved, _clock.UtcNow, resolvedAt: _clock.UtcNow.AddDays(-1));

        var count = await _sut.AutoCloseResolvedTicketsAsync(default);

        Assert.Equal(1, count);
        Assert.Equal(TicketStatus.Closed, old.Status);
        Assert.Equal(TicketStatus.Resolved, recent.Status);
    }

    private Ticket AddTicket(TicketStatus status, DateTime resolutionDueAt, DateTime? firstResponseDueAt = null,
        DateTime? resolvedAt = null)
    {
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = "Ticket",
            Description = "Ticket",
            Status = status,
            Category = _category,
            Customer = _customer,
            Assignee = _agent,
            Team = _team,
            CreatedAt = _clock.UtcNow.AddDays(-5),
            ResolutionDueAt = resolutionDueAt,
            FirstResponseDueAt = firstResponseDueAt ?? resolutionDueAt,
            FirstRespondedAt = firstResponseDueAt is null ? _clock.UtcNow.AddDays(-5) : null,
            ResolvedAt = resolvedAt
        };
        _db.Tickets.Add(ticket);
        _db.SaveChanges();
        return ticket;
    }

    private static User NewUser(UserRole role) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{Guid.NewGuid():N}@test.com",
        FullName = role.ToString(),
        Role = role,
        PasswordHash = "hash"
    };
}
