using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeamDesk.Application.Common;
using TeamDesk.Application.Notifications;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;

namespace TeamDesk.UnitTests.Common;

public class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
}

public class FakeCurrentUser : ICurrentUser
{
    public Guid Id { get; set; }
    public UserRole Role { get; set; } = UserRole.Admin;
    public bool IsAuthenticated => Id != Guid.Empty;
}

public static class TestDb
{
    /// <summary>A fresh in-memory database for every test, so tests never affect each other.</summary>
    public static AppDbContext Create()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        db.Database.EnsureCreated(); // adds the seed data, e.g. the 4 SLA policies
        return db;
    }
}

public static class TestServices
{
    public static NotificationService Notifications(AppDbContext db, FakeCurrentUser currentUser, FakeClock clock) =>
        new(db, currentUser, clock, Options.Create(new AppOptions()));
}
