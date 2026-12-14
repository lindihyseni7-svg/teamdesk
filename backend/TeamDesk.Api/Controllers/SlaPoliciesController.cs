using Microsoft.AspNetCore.Mvc;

namespace TeamDesk.Controllers;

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
