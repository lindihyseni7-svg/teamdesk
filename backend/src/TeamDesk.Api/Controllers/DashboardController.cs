using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Common.Security;
using TeamDesk.Application.Dashboard;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<MyDashboardDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        Ok(await dashboard.GetMineAsync(cancellationToken));

    /// <param name="days">7, 30 or 90 in the UI (any value from 1 to 365 works).</param>
    [HttpGet("overview")]
    [HasPermission(Permissions.DashboardOverview)]
    [ProducesResponseType<OverviewDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        Ok(await dashboard.GetOverviewAsync(days, cancellationToken));

    [HttpGet("agents")]
    [HasPermission(Permissions.DashboardOverview)]
    [ProducesResponseType<IReadOnlyList<AgentPerformanceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAgents([FromQuery] int days = 30, CancellationToken cancellationToken = default) =>
        Ok(await dashboard.GetAgentPerformanceAsync(days, cancellationToken));
}
