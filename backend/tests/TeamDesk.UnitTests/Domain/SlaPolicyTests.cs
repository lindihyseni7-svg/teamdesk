using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.UnitTests.Domain;

public class SlaPolicyTests
{
    private static readonly DateTime CreatedAt = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);

    private static SlaPolicy UrgentPolicy() => new()
    {
        Priority = TicketPriority.Urgent,
        FirstResponseMinutes = 60,
        ResolutionMinutes = 8 * 60
    };

    [Fact]
    public void FirstResponseDueAt_AddsFirstResponseMinutesToCreationTime()
    {
        var dueAt = UrgentPolicy().FirstResponseDueAt(CreatedAt);

        Assert.Equal(new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc), dueAt);
    }

    [Fact]
    public void ResolutionDueAt_AddsResolutionMinutesToCreationTime()
    {
        var dueAt = UrgentPolicy().ResolutionDueAt(CreatedAt);

        Assert.Equal(new DateTime(2026, 12, 14, 17, 0, 0, DateTimeKind.Utc), dueAt);
    }

    [Theory]
    [InlineData(24 * 60, 2026, 12, 15)]
    [InlineData(3 * 24 * 60, 2026, 12, 17)]
    [InlineData(7 * 24 * 60, 2026, 12, 21)]
    public void ResolutionDueAt_HandlesMultiDayTargets(int minutes, int year, int month, int day)
    {
        var policy = new SlaPolicy { FirstResponseMinutes = 60, ResolutionMinutes = minutes };

        var dueAt = policy.ResolutionDueAt(CreatedAt);

        Assert.Equal(new DateTime(year, month, day, 9, 0, 0, DateTimeKind.Utc), dueAt);
    }
}
