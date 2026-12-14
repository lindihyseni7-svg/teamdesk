namespace TeamDesk.Application.Teams;

public record TeamDto(
    int Id,
    string Name,
    string? Description,
    Guid? ManagerId,
    string? ManagerName,
    int MemberCount,
    DateTime CreatedAt);

public record TeamMemberDto(Guid Id, string FullName, string Email, string Role, bool IsActive);

public record TeamDetailsDto(
    int Id,
    string Name,
    string? Description,
    Guid? ManagerId,
    string? ManagerName,
    IReadOnlyList<TeamMemberDto> Members);

public record SaveTeamRequest(string Name, string? Description, Guid? ManagerId);

public record AddTeamMemberRequest(Guid UserId);
