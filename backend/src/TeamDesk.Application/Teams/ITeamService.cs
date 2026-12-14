namespace TeamDesk.Application.Teams;

public interface ITeamService
{
    Task<IReadOnlyList<TeamDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<TeamDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<TeamDetailsDto> CreateAsync(SaveTeamRequest request, CancellationToken cancellationToken);
    Task<TeamDetailsDto> UpdateAsync(int id, SaveTeamRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
    Task<TeamDetailsDto> AddMemberAsync(int teamId, AddTeamMemberRequest request, CancellationToken cancellationToken);
    Task<TeamDetailsDto> RemoveMemberAsync(int teamId, Guid userId, CancellationToken cancellationToken);
}
