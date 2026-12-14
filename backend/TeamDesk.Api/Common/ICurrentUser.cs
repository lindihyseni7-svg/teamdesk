
namespace TeamDesk.Common;

public interface ICurrentUser
{
    Guid Id { get; }
    UserRole Role { get; }
    bool IsAuthenticated { get; }
}
