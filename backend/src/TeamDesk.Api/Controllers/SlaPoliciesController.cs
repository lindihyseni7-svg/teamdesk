using Microsoft.AspNetCore.Mvc;
using TeamDesk.Application.SlaPolicies;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/sla-policies")]
public class SlaPoliciesController(ISlaPolicyService slaPolicies) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SlaPolicyDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await slaPolicies.GetAllAsync(cancellationToken));
    }
}
