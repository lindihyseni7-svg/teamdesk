namespace TeamDesk.Application.Dashboard;

/// <summary>Numbers for the signed-in user's home page, counted over the tickets they can see.</summary>
public record MyDashboardDto(
    int Open,
    int InProgress,
    int Resolved,
    int Closed,
    int Overdue,
    int AssignedToMe,
    int UnassignedInMyTeam);

public record CountByKey(string Key, int Count);

public record DailyCount(DateOnly Date, int Created, int Resolved);

public record OverviewDto(
    int Days,
    int CreatedInPeriod,
    int ResolvedInPeriod,
    int OpenNow,
    int OverdueNow,
    int EscalatedInPeriod,
    double? AverageFirstResponseMinutes,
    double? AverageResolutionHours,
    double? SlaCompliancePercent,
    IReadOnlyList<CountByKey> ByStatus,
    IReadOnlyList<CountByKey> OpenByPriority,
    IReadOnlyList<DailyCount> PerDay);

public record AgentPerformanceDto(
    Guid AgentId,
    string AgentName,
    string? TeamName,
    int OpenAssigned,
    int ResolvedInPeriod,
    double? AverageResolutionHours,
    double? SlaCompliancePercent);
