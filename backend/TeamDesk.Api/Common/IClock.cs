namespace TeamDesk.Common;

// The only two interfaces in the project. They exist for the tests:
// a test can set the time (FakeClock) or pretend to be any user (FakeCurrentUser).

/// <summary>"What time is it?" Use this instead of DateTime.UtcNow, so tests can control the time.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>The real clock used by the running app.</summary>
public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
