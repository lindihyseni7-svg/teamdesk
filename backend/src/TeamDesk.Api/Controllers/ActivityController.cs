using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Common.Models;
using TeamDesk.Application.Common.Security;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/activity")]
[HasPermission(Permissions.ActivityViewAll)]
public class ActivityController(IActivityService activity) : ControllerBase
{
    /// <summary>The global audit log for admins, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ActivityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ActivityQuery query, CancellationToken cancellationToken) =>
        Ok(await activity.GetAllAsync(query, cancellationToken));
}
