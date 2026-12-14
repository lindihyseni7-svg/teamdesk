using TeamDesk.Application.Dashboard;
using TeamDesk.Application.Tickets;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Dashboard;

public class DashboardServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly DashboardService _sut;

    private readonly User _customer = NewUser(UserRole.Customer);
    private readonly User _agent = NewUser(UserRole.Agent);
    private readonly Category _category = new() { Name = "Technical" };

    public DashboardServiceTests()
    {
        _db.AddRange(_customer, _agent, _category);
        _db.SaveChanges();
        _sut = new DashboardService(_db, new TicketAccess(_db, _currentUser), _clock);
    }

    [Fact]
    public async Task Overview_CalculatesSlaComplianceAndAverages()
    {
        // Resolved in 2 hours (on time) and in 10 hours (late, deadline was 8 hours).
        AddResolvedTicket(hoursToResolve: 2, deadlineHours: 8);
        AddResolvedTicket(hoursToResolve: 10, deadlineHours: 8);

        var overview = await _sut.GetOverviewAsync(7, default);

        Assert.Equal(2, overview.ResolvedInPeriod);
        Assert.Equal(50, overview.SlaCompliancePercent);
        Assert.Equal(6, overview.AverageResolutionHours);
        Assert.Equal(7, overview.PerDay.Count);
    }

    [Fact]
    public async Task Overview_WithNoTickets_ReturnsNullAverages()
    {
        var overview = await _sut.GetOverviewAsync(30, default);

        Assert.Null(overview.SlaCompliancePercent);
        Assert.Null(overview.AverageResolutionHours);
    }

    [Fact]
    public async Task Mine_ForCustomer_CountsOnlyOwnTickets()
    {
        AddResolvedTicket(2, 8);
        _currentUser.Id = _customer.Id;
        _currentUser.Role = UserRole.Customer;

        var mine = await _sut.GetMineAsync(default);

        Assert.Equal(1, mine.Resolved);
        Assert.Equal(0, mine.Open);
    }

    private void AddResolvedTicket(int hoursToResolve, int deadlineHours)
    {
        var createdAt = _clock.UtcNow.AddDays(-1);
        _db.Tickets.Add(new Ticket
        {
            Id = Guid.NewGuid(),
            Title = "T",
            Description = "T",
            Category = _category,
            Customer = _customer,
            Assignee = _agent,
            Status = TicketStatus.Resolved,
            CreatedAt = createdAt,
            ResolvedAt = createdAt.AddHours(hoursToResolve),
            ResolutionDueAt = createdAt.AddHours(deadlineHours),
            FirstResponseDueAt = createdAt.AddHours(1)
        });
        _db.SaveChanges();
    }

    private static User NewUser(UserRole role) => new()
    {
        Id = Guid.NewGuid(), Email = $"{Guid.NewGuid():N}@test.com", FullName = role.ToString(), Role = role, PasswordHash = "x"
    };
}
