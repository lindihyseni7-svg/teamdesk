using Microsoft.EntityFrameworkCore;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.UnitTests.Common;

namespace TeamDesk.UnitTests.Notifications;

public class NotificationServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly User _user = new() { Id = Guid.NewGuid(), Email = "ana@test.com", FullName = "Ana", Role = UserRole.Customer };

    public NotificationServiceTests()
    {
        _db.Users.Add(_user);
        _db.SaveChanges();
        _currentUser.Id = _user.Id;
    }

    [Fact]
    public async Task Notify_WithEmail_AddsNotificationAndOutboxEmail()
    {
        var sut = TestServices.Notifications(_db, _currentUser, _clock);

        await sut.NotifyAsync(_user.Id, NotificationType.StatusChanged, "Resolved", null, sendEmail: true, default);
        await _db.SaveChangesAsync();

        Assert.Equal(1, await _db.Notifications.CountAsync());
        var email = await _db.EmailOutbox.SingleAsync();
        Assert.Equal("ana@test.com", email.ToEmail);
        Assert.Equal(EmailStatus.Pending, email.Status);
    }

    [Fact]
    public async Task Notify_InactiveUser_DoesNothing()
    {
        _user.IsActive = false;
        await _db.SaveChangesAsync();
        var sut = TestServices.Notifications(_db, _currentUser, _clock);

        await sut.NotifyAsync(_user.Id, NotificationType.StatusChanged, "Resolved", null, sendEmail: true, default);
        await _db.SaveChangesAsync();

        Assert.Equal(0, await _db.Notifications.CountAsync());
        Assert.Equal(0, await _db.EmailOutbox.CountAsync());
    }

    [Fact]
    public async Task UnreadCount_AndMarkAllAsRead()
    {
        var sut = TestServices.Notifications(_db, _currentUser, _clock);
        await sut.NotifyAsync(_user.Id, NotificationType.NewComment, "One", null, false, default);
        await sut.NotifyAsync(_user.Id, NotificationType.NewComment, "Two", null, false, default);
        await _db.SaveChangesAsync();

        Assert.Equal(2, (await sut.GetUnreadCountAsync(default)).Count);

        await sut.MarkAllAsReadAsync(default);

        Assert.Equal(0, (await sut.GetUnreadCountAsync(default)).Count);
    }
}
