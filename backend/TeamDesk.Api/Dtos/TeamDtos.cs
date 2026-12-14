using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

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

public record SaveTeamRequest([Required, MaxLength(100)] string Name, [MaxLength(500)] string? Description, Guid? ManagerId);

public record AddTeamMemberRequest(Guid UserId);
