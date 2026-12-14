using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Common.Security;
using TeamDesk.Application.SlaPolicies;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/sla-policies")]
public class SlaPoliciesController(ISlaPolicyService slaPolicies) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.SlaView)]
    [ProducesResponseType<IReadOnlyList<SlaPolicyDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await slaPolicies.GetAllAsync(cancellationToken));

    [HttpPut("{priority}")]
    [HasPermission(Permissions.SlaManage)]
    [ProducesResponseType<SlaPolicyDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(TicketPriority priority, UpdateSlaPolicyRequest request, CancellationToken cancellationToken) =>
        Ok(await slaPolicies.UpdateAsync(priority, request, cancellationToken));
}
