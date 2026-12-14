using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Common.Models;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Users;

public class UserService(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ChangeRoleRequest> roleValidator) : IUserService
{
    public async Task<PagedResult<UserDto>> GetAllAsync(UserQuery query, CancellationToken cancellationToken)
    {
        var users = db.Users.AsNoTracking();

        if (query.Role is not null) users = users.Where(u => u.Role == query.Role);
        if (query.TeamId is not null) users = users.Where(u => u.TeamId == query.TeamId);
        if (query.IsActive is not null) users = users.Where(u => u.IsActive == query.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            users = users.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        return await users
            .OrderBy(u => u.FullName)
            .Select(ToDto)
            .ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<UserDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("User not found.");
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = request.FullName.Trim(),
            Role = request.Role,
            CreatedAt = clock.UtcNow
        };
        user.PasswordHash = passwordHasher.Hash(request.Password);
        await SetTeamAsync(user, request.TeamId, cancellationToken);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(user.Id, cancellationToken);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await FindAsync(id, cancellationToken);
        user.FullName = request.FullName.Trim();
        await SetTeamAsync(user, request.TeamId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<UserDto> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken)
    {
        await roleValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (id == currentUser.Id)
        {
            throw new ConflictException("You cannot change your own role.");
        }

        var user = await FindAsync(id, cancellationToken);
        user.Role = request.Role;

        // Only agents and managers belong to a team.
        if (!CanBelongToTeam(user.Role))
        {
            user.TeamId = null;
        }

        // A user who is no longer a manager cannot keep managing a team.
        if (user.Role != UserRole.Manager)
        {
            await db.Teams.Where(t => t.ManagerId == user.Id)
                .ForEachAsync(t => t.ManagerId = null, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<UserDto> ChangeStatusAsync(Guid id, ChangeStatusRequest request, CancellationToken cancellationToken)
    {
        if (id == currentUser.Id && !request.IsActive)
        {
            throw new ConflictException("You cannot deactivate your own account.");
        }

        var user = await FindAsync(id, cancellationToken);
        user.IsActive = request.IsActive;

        // A deactivated user is logged out everywhere.
        if (!request.IsActive)
        {
            var now = clock.UtcNow;
            await db.RefreshTokens.Where(t => t.UserId == id && t.RevokedAt == null)
                .ForEachAsync(t => t.RevokedAt = now, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task SetTeamAsync(User user, int? teamId, CancellationToken cancellationToken)
    {
        if (teamId is null)
        {
            user.TeamId = null;
            return;
        }

        if (!CanBelongToTeam(user.Role))
        {
            throw new ConflictException("Only agents and managers can belong to a team.");
        }

        if (!await db.Teams.AnyAsync(t => t.Id == teamId, cancellationToken))
        {
            throw new NotFoundException("Team not found.");
        }

        user.TeamId = teamId;
    }

    private async Task<User> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
        ?? throw new NotFoundException("User not found.");

    private static bool CanBelongToTeam(UserRole role) => role is UserRole.Agent or UserRole.Manager;

    private static readonly System.Linq.Expressions.Expression<Func<User, UserDto>> ToDto = u => new UserDto(
        u.Id,
        u.Email,
        u.FullName,
        u.Role.ToString(),
        u.IsActive,
        u.TeamId,
        u.Team != null ? u.Team.Name : null,
        u.CreatedAt,
        u.LastLoginAt);
}
