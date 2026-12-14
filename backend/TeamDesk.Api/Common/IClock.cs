namespace TeamDesk.Common;

public interface IClock
{
    DateTime UtcNow { get; }
}
