using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Common.Models;
using TeamDesk.Application.Common.Security;
using TeamDesk.Application.Tickets;

namespace TeamDesk.Api.Controllers;

/// <summary>
/// Every signed-in user can call these endpoints. Which tickets they see and what they may change
/// is decided in TicketService (customers: own tickets, agents: team tickets, managers/admins: all).
/// </summary>
[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketsController(ITicketService tickets, IActivityService activity) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<TicketListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] TicketQuery query, CancellationToken cancellationToken) =>
        Ok(await tickets.GetAllAsync(query, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await tickets.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.TicketsCreate)]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await tickets.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateTicketRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.UpdateAsync(id, request, cancellationToken));

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeTicketStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.ChangeStatusAsync(id, request, cancellationToken));

    [HttpPatch("{id:guid}/priority")]
    [HasPermission(Permissions.TicketsViewTeam)]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePriority(Guid id, ChangeTicketPriorityRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.ChangePriorityAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/claim")]
    [HasPermission(Permissions.TicketsClaim)]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Claim(Guid id, CancellationToken cancellationToken) =>
        Ok(await tickets.ClaimAsync(id, cancellationToken));

    [HttpPost("{id:guid}/assign")]
    [HasPermission(Permissions.TicketsAssign)]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Assign(Guid id, AssignTicketRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.AssignAsync(id, request, cancellationToken));

    [HttpGet("{id:guid}/activity")]
    [HasPermission(Permissions.ActivityView)]
    [ProducesResponseType<IReadOnlyList<ActivityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivity(Guid id, CancellationToken cancellationToken)
    {
        await tickets.GetByIdAsync(id, cancellationToken); // 404 if the user cannot see the ticket
        return Ok(await activity.GetForTicketAsync(id, cancellationToken));
    }
}
