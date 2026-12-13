using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Common.Security;
using TeamDesk.Application.SlaPolicies;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/sla-policies")]
[HasPermission(Permissions.SlaView)]
public class SlaPoliciesController(ISlaPolicyService slaPolicies) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SlaPolicyDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await slaPolicies.GetAllAsync(cancellationToken));
    }
}
