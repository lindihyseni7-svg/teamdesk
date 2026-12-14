using TeamDesk.Application.Activity;
using TeamDesk.Application.Comments;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Comments;

public class CommentServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly CommentService _sut;

    private readonly User _customer;
    private readonly User _agent;
    private readonly Ticket _ticket;

    public CommentServiceTests()
    {
        var team = new Team { Name = "Support" };
        var category = new Category { Name = "Technical", DefaultTeam = team };
        _customer = new User { Id = Guid.NewGuid(), Email = "c@test.com", FullName = "Customer", Role = UserRole.Customer };
        _agent = new User { Id = Guid.NewGuid(), Email = "a@test.com", FullName = "Agent", Role = UserRole.Agent, Team = team };
        _ticket = new Ticket
        {
            Id = Guid.NewGuid(), Title = "Help", Description = "Help", Category = category, Team = team,
            Customer = _customer, Assignee = _agent, CreatedAt = _clock.UtcNow
        };
        _db.AddRange(team, category, _customer, _agent, _ticket);
        _db.SaveChanges();

        var access = new TicketAccess(_db, _currentUser);
        _sut = new CommentService(_db, access, new ActivityService(_db, _currentUser, _clock),
            TestServices.Notifications(_db, _currentUser, _clock), _clock,
            new AddCommentRequestValidator(), new EditCommentRequestValidator());
    }

    [Fact]
    public async Task InternalNotes_AreHiddenFromCustomer()
    {
        SignInAs(_agent);
        await _sut.AddAsync(_ticket.Id, new AddCommentRequest("Public reply"), default);
        await _sut.AddAsync(_ticket.Id, new AddCommentRequest("Internal note", IsInternal: true), default);

        SignInAs(_customer);
        var visible = await _sut.GetForTicketAsync(_ticket.Id, default);

        Assert.Single(visible);
        Assert.Equal("Public reply", visible[0].Body);
    }

    [Fact]
    public async Task Customer_CannotWriteInternalNote()
    {
        SignInAs(_customer);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.AddAsync(_ticket.Id, new AddCommentRequest("Secret", IsInternal: true), default));
    }

    [Fact]
    public async Task FirstPublicStaffReply_SetsFirstRespondedAt()
    {
        SignInAs(_agent);
        await _sut.AddAsync(_ticket.Id, new AddCommentRequest("Internal", IsInternal: true), default);
        Assert.Null(_ticket.FirstRespondedAt);

        await _sut.AddAsync(_ticket.Id, new AddCommentRequest("Hello"), default);
        Assert.Equal(_clock.UtcNow, _ticket.FirstRespondedAt);
    }

    [Fact]
    public async Task Edit_AfterFifteenMinutes_ThrowsForbidden()
    {
        SignInAs(_customer);
        var comment = await _sut.AddAsync(_ticket.Id, new AddCommentRequest("Typo"), default);

        _clock.UtcNow = _clock.UtcNow.AddMinutes(16);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.EditAsync(comment.Id, new EditCommentRequest("Fixed"), default));
    }

    private void SignInAs(User user)
    {
        _currentUser.Id = user.Id;
        _currentUser.Role = user.Role;
    }
}
