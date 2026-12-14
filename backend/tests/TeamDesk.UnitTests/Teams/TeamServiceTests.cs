using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Teams;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Teams;

public class TeamServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeCurrentUser _currentUser = new() { Id = Guid.NewGuid(), Role = UserRole.Admin };
    private readonly TeamService _sut;

    public TeamServiceTests()
    {
        _sut = new TeamService(_db, _currentUser, new FakeClock(), new SaveTeamRequestValidator());
    }

    [Fact]
    public async Task Create_WithManager_LinksManagerToTeam()
    {
        var manager = await AddUserAsync(UserRole.Manager);

        var team = await _sut.CreateAsync(new SaveTeamRequest("Support", null, manager.Id), default);

        Assert.Equal(manager.Id, team.ManagerId);
        Assert.Equal(team.Id, manager.TeamId);
    }

    [Fact]
    public async Task Create_WithAgentAsManager_ThrowsConflict()
    {
        var agent = await AddUserAsync(UserRole.Agent);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateAsync(new SaveTeamRequest("Support", null, agent.Id), default));
    }

    [Fact]
    public async Task Create_WithDuplicateName_ThrowsConflict()
    {
        await _sut.CreateAsync(new SaveTeamRequest("Support", null, null), default);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateAsync(new SaveTeamRequest("support", null, null), default));
    }

    [Fact]
    public async Task AddMember_ByManagerOfAnotherTeam_ThrowsForbidden()
    {
        var team = await _sut.CreateAsync(new SaveTeamRequest("Support", null, null), default);
        var agent = await AddUserAsync(UserRole.Agent);
        _currentUser.Role = UserRole.Manager;

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.AddMemberAsync(team.Id, new AddTeamMemberRequest(agent.Id), default));
    }

    [Fact]
    public async Task AddMember_ByOwnManager_AddsAgent()
    {
        var manager = await AddUserAsync(UserRole.Manager);
        var team = await _sut.CreateAsync(new SaveTeamRequest("Support", null, manager.Id), default);
        var agent = await AddUserAsync(UserRole.Agent);
        _currentUser.Id = manager.Id;
        _currentUser.Role = UserRole.Manager;

        var result = await _sut.AddMemberAsync(team.Id, new AddTeamMemberRequest(agent.Id), default);

        Assert.Contains(result.Members, m => m.Id == agent.Id);
    }

    [Fact]
    public async Task Delete_TeamWithMembers_ThrowsConflict()
    {
        var team = await _sut.CreateAsync(new SaveTeamRequest("Support", null, null), default);
        var agent = await AddUserAsync(UserRole.Agent);
        await _sut.AddMemberAsync(team.Id, new AddTeamMemberRequest(agent.Id), default);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(team.Id, default));
    }

    private async Task<User> AddUserAsync(UserRole role)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@test.com",
            FullName = role.ToString(),
            Role = role,
            PasswordHash = "hash"
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }
}
