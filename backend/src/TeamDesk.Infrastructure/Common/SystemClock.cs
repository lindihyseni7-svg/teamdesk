using TeamDesk.Application.Common.Interfaces;

namespace TeamDesk.Infrastructure.Common;

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
