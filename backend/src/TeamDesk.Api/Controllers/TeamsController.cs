using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Common.Security;
using TeamDesk.Application.Teams;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/teams")]
public class TeamsController(ITeamService teams) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.TeamsView)]
    [ProducesResponseType<IReadOnlyList<TeamDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await teams.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.TeamsView)]
    [ProducesResponseType<TeamDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await teams.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.TeamsManage)]
    [ProducesResponseType<TeamDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await teams.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = team.Id }, team);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.TeamsManage)]
    [ProducesResponseType<TeamDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, SaveTeamRequest request, CancellationToken cancellationToken) =>
        Ok(await teams.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.TeamsManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await teams.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/members")]
    [HasPermission(Permissions.TeamMembersManage)]
    [ProducesResponseType<TeamDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddMember(int id, AddTeamMemberRequest request, CancellationToken cancellationToken) =>
        Ok(await teams.AddMemberAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}/members/{userId:guid}")]
    [HasPermission(Permissions.TeamMembersManage)]
    [ProducesResponseType<TeamDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveMember(int id, Guid userId, CancellationToken cancellationToken) =>
        Ok(await teams.RemoveMemberAsync(id, userId, cancellationToken));
}
