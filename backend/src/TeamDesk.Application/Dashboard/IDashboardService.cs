namespace TeamDesk.Application.Dashboard;

public interface IDashboardService
{
    Task<MyDashboardDto> GetMineAsync(CancellationToken cancellationToken);
    Task<OverviewDto> GetOverviewAsync(int days, CancellationToken cancellationToken);
    Task<IReadOnlyList<AgentPerformanceDto>> GetAgentPerformanceAsync(int days, CancellationToken cancellationToken);
}
