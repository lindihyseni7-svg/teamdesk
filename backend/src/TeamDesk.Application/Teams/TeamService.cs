using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Teams;

public class TeamService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<SaveTeamRequest> validator) : ITeamService
{
    public async Task<IReadOnlyList<TeamDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await db.Teams.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TeamDto(
                t.Id,
                t.Name,
                t.Description,
                t.ManagerId,
                t.Manager != null ? t.Manager.FullName : null,
                t.Members.Count,
                t.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<TeamDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await db.Teams.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TeamDetailsDto(
                t.Id,
                t.Name,
                t.Description,
                t.ManagerId,
                t.Manager != null ? t.Manager.FullName : null,
                t.Members
                    .OrderBy(m => m.FullName)
                    .Select(m => new TeamMemberDto(m.Id, m.FullName, m.Email, m.Role.ToString(), m.IsActive))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Team not found.");
    }

    public async Task<TeamDetailsDto> CreateAsync(SaveTeamRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureUniqueNameAsync(request.Name, null, cancellationToken);

        var team = new Team
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            CreatedAt = clock.UtcNow
        };
        db.Teams.Add(team);
        await db.SaveChangesAsync(cancellationToken);

        // The manager is set after the team has an id, because team and manager point at each other.
        if (request.ManagerId is not null)
        {
            await SetManagerAsync(team, request.ManagerId.Value, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        return await GetByIdAsync(team.Id, cancellationToken);
    }

    public async Task<TeamDetailsDto> UpdateAsync(int id, SaveTeamRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var team = await FindAsync(id, cancellationToken);
        await EnsureUniqueNameAsync(request.Name, id, cancellationToken);

        team.Name = request.Name.Trim();
        team.Description = request.Description?.Trim();

        if (request.ManagerId is null)
        {
            team.ManagerId = null;
        }
        else if (request.ManagerId != team.ManagerId)
        {
            await SetManagerAsync(team, request.ManagerId.Value, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var team = await FindAsync(id, cancellationToken);

        if (await db.Users.AnyAsync(u => u.TeamId == id, cancellationToken))
        {
            throw new ConflictException("Remove all members before deleting the team.");
        }

        db.Teams.Remove(team);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<TeamDetailsDto> AddMemberAsync(int teamId, AddTeamMemberRequest request, CancellationToken cancellationToken)
    {
        var team = await FindAsync(teamId, cancellationToken);
        EnsureCanManageMembers(team);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (user.Role != UserRole.Agent)
        {
            throw new ConflictException("Only agents can be added as team members.");
        }

        // An agent works in one team at a time, so adding moves them from their old team.
        user.TeamId = team.Id;
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(teamId, cancellationToken);
    }

    public async Task<TeamDetailsDto> RemoveMemberAsync(int teamId, Guid userId, CancellationToken cancellationToken)
    {
        var team = await FindAsync(teamId, cancellationToken);
        EnsureCanManageMembers(team);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TeamId == teamId, cancellationToken)
            ?? throw new NotFoundException("User is not a member of this team.");

        if (team.ManagerId == user.Id)
        {
            throw new ConflictException("The team manager cannot be removed. Change the manager first.");
        }

        user.TeamId = null;
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(teamId, cancellationToken);
    }

    private async Task SetManagerAsync(Team team, Guid managerId, CancellationToken cancellationToken)
    {
        var manager = await db.Users.FirstOrDefaultAsync(u => u.Id == managerId, cancellationToken)
            ?? throw new NotFoundException("Manager not found.");

        if (manager.Role != UserRole.Manager || !manager.IsActive)
        {
            throw new ConflictException("The team manager must be an active user with the Manager role.");
        }

        if (await db.Teams.AnyAsync(t => t.ManagerId == managerId && t.Id != team.Id, cancellationToken))
        {
            throw new ConflictException("This manager already manages another team.");
        }

        team.ManagerId = manager.Id;
        manager.TeamId = team.Id;
    }

    // Admins manage every team, managers only their own.
    private void EnsureCanManageMembers(Team team)
    {
        if (currentUser.Role == UserRole.Manager && team.ManagerId != currentUser.Id)
        {
            throw new ForbiddenException("Managers can only change the members of their own team.");
        }
    }

    private async Task EnsureUniqueNameAsync(string name, int? exceptId, CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToLower();
        if (await db.Teams.AnyAsync(t => t.Name.ToLower() == normalized && t.Id != exceptId, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.");
        }
    }

    private async Task<Team> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Teams.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException("Team not found.");
}
