using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Tickets;

public class TicketServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly TicketService _sut;

    private readonly Team _support;
    private readonly Category _category;
    private readonly User _customer;
    private readonly User _agent;
    private readonly User _otherCustomer;
    private readonly User _manager;

    public TicketServiceTests()
    {
        _support = new Team { Name = "Support" };
        _category = new Category { Name = "Technical", DefaultTeam = _support };
        _customer = NewUser(UserRole.Customer);
        _otherCustomer = NewUser(UserRole.Customer);
        _agent = NewUser(UserRole.Agent, _support);
        _manager = NewUser(UserRole.Manager, _support);
        _db.AddRange(_support, _category, _customer, _otherCustomer, _agent, _manager);
        _db.SaveChanges();

        var access = new TicketAccess(_db, _currentUser);
        _sut = new TicketService(_db, access, new ActivityService(_db, _currentUser, _clock),
            TestServices.Notifications(_db, _currentUser, _clock), _clock,
            new CreateTicketRequestValidator(), new UpdateTicketRequestValidator(), new ChangeTicketStatusRequestValidator());
    }

    [Fact]
    public async Task Create_SetsTeamFromCategoryAndSlaDeadlines()
    {
        SignInAs(_customer);

        var ticket = await _sut.CreateAsync(new CreateTicketRequest("Login fails", "Error 500", _category.Id, TicketPriority.Urgent), default);

        Assert.Equal(_support.Id, ticket.TeamId);
        Assert.Equal(_clock.UtcNow.AddHours(1), ticket.FirstResponseDueAt);
        Assert.Equal(_clock.UtcNow.AddHours(8), ticket.ResolutionDueAt);
        Assert.Equal(1, await _db.ActivityLogs.CountAsync());
    }

    [Fact]
    public async Task GetById_OtherCustomersTicket_ThrowsNotFound()
    {
        var ticket = await CreateTicketAsync();
        SignInAs(_otherCustomer);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(ticket.Id, default));
    }

    [Fact]
    public async Task GetAll_Customer_SeesOnlyOwnTickets()
    {
        await CreateTicketAsync();
        SignInAs(_otherCustomer);
        await _sut.CreateAsync(new CreateTicketRequest("Other", "Other", _category.Id), default);

        var result = await _sut.GetAllAsync(new TicketQuery(), default);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Other", result.Items[0].Title);
    }

    [Fact]
    public async Task Claim_ThenStart_MovesToInProgress()
    {
        var ticket = await CreateTicketAsync();
        SignInAs(_agent);

        await _sut.ClaimAsync(ticket.Id, default);
        var started = await _sut.ChangeStatusAsync(ticket.Id, new ChangeTicketStatusRequest(TicketStatus.InProgress), default);

        Assert.Equal("InProgress", started.Status);
        Assert.Equal(_agent.Id, started.AssigneeId);
    }

    [Fact]
    public async Task Start_WithoutAssignee_ThrowsConflict()
    {
        var ticket = await CreateTicketAsync();
        SignInAs(_manager);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.ChangeStatusAsync(ticket.Id, new ChangeTicketStatusRequest(TicketStatus.InProgress), default));
    }

    [Fact]
    public async Task Customer_CannotResolveTicket()
    {
        var ticket = await CreateTicketAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ChangeStatusAsync(ticket.Id, new ChangeTicketStatusRequest(TicketStatus.Resolved), default));
    }

    [Fact]
    public async Task Manager_ClosingUnresolvedTicket_NeedsReason()
    {
        var ticket = await CreateTicketAsync();
        SignInAs(_manager);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.ChangeStatusAsync(ticket.Id, new ChangeTicketStatusRequest(TicketStatus.Closed), default));

        var closed = await _sut.ChangeStatusAsync(ticket.Id, new ChangeTicketStatusRequest(TicketStatus.Closed, "Spam"), default);
        Assert.Equal("Closed", closed.Status);
    }

    [Fact]
    public async Task ChangePriority_RecalculatesDeadlinesFromCreationTime()
    {
        var ticket = await CreateTicketAsync(); // Medium: resolution in 3 days
        SignInAs(_agent);
        _clock.UtcNow = _clock.UtcNow.AddHours(2);

        var updated = await _sut.ChangePriorityAsync(ticket.Id, new ChangeTicketPriorityRequest(TicketPriority.Urgent), default);

        Assert.Equal(ticket.CreatedAt.AddHours(8), updated.ResolutionDueAt);
    }

    [Fact]
    public async Task Assign_ToCustomer_ThrowsConflict()
    {
        var ticket = await CreateTicketAsync();
        SignInAs(_manager);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.AssignAsync(ticket.Id, new AssignTicketRequest(_otherCustomer.Id), default));
    }

    private async Task<TicketDetailsDto> CreateTicketAsync()
    {
        SignInAs(_customer);
        return await _sut.CreateAsync(new CreateTicketRequest("Login fails", "Error 500", _category.Id), default);
    }

    private void SignInAs(User user)
    {
        _currentUser.Id = user.Id;
        _currentUser.Role = user.Role;
    }

    private static User NewUser(UserRole role, Team? team = null) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{Guid.NewGuid():N}@test.com",
        FullName = role.ToString(),
        Role = role,
        Team = team,
        PasswordHash = "hash"
    };
}
