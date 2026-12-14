using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Users;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Identity;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Users;

public class UserServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _admin = new() { Id = Guid.NewGuid(), Role = UserRole.Admin };
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(_db, new PasswordHasher(), _admin, _clock,
            new CreateUserRequestValidator(), new UpdateUserRequestValidator(), new ChangeRoleRequestValidator());
    }

    [Fact]
    public async Task Create_CustomerWithTeam_ThrowsConflict()
    {
        var team = await AddTeamAsync();

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(
            new CreateUserRequest("Ana", "ana@test.com", "Secret123", UserRole.Customer, team.Id), default));
    }

    [Fact]
    public async Task Create_AgentWithTeam_SavesTeam()
    {
        var team = await AddTeamAsync();

        var user = await _sut.CreateAsync(
            new CreateUserRequest("Ana", "ana@test.com", "Secret123", UserRole.Agent, team.Id), default);

        Assert.Equal(team.Id, user.TeamId);
        Assert.Equal("Agent", user.Role);
    }

    [Fact]
    public async Task ChangeRole_ToCustomer_RemovesTeam()
    {
        var team = await AddTeamAsync();
        var agent = await _sut.CreateAsync(
            new CreateUserRequest("Ana", "ana@test.com", "Secret123", UserRole.Agent, team.Id), default);

        var updated = await _sut.ChangeRoleAsync(agent.Id, new ChangeRoleRequest(UserRole.Customer), default);

        Assert.Null(updated.TeamId);
    }

    [Fact]
    public async Task ChangeRole_OfYourself_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.ChangeRoleAsync(_admin.Id, new ChangeRoleRequest(UserRole.Agent), default));
    }

    [Fact]
    public async Task Deactivate_RevokesRefreshTokens()
    {
        var user = await _sut.CreateAsync(
            new CreateUserRequest("Ana", "ana@test.com", "Secret123", UserRole.Agent, null), default);
        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UserId = user.Id, TokenHash = "abc", ExpiresAt = _clock.UtcNow.AddDays(7)
        });
        await _db.SaveChangesAsync();

        await _sut.ChangeStatusAsync(user.Id, new ChangeStatusRequest(false), default);

        Assert.NotNull((await _db.RefreshTokens.SingleAsync()).RevokedAt);
    }

    [Fact]
    public async Task GetAll_FiltersByRoleAndSearch()
    {
        await _sut.CreateAsync(new CreateUserRequest("Ana Berisha", "ana@test.com", "Secret123", UserRole.Agent, null), default);
        await _sut.CreateAsync(new CreateUserRequest("Besa Gashi", "besa@test.com", "Secret123", UserRole.Agent, null), default);
        await _sut.CreateAsync(new CreateUserRequest("Ana Hoxha", "hoxha@test.com", "Secret123", UserRole.Customer, null), default);

        var result = await _sut.GetAllAsync(new UserQuery(Role: UserRole.Agent, Search: "ana"), default);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Ana Berisha", result.Items[0].FullName);
    }

    private async Task<Team> AddTeamAsync()
    {
        var team = new Team { Name = "Support" };
        _db.Teams.Add(team);
        await _db.SaveChangesAsync();
        return team;
    }
}
