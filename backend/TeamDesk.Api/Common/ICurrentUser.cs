
namespace TeamDesk.Common;

/// <summary>The user who sent the current request (read from the JWT in Security/CurrentUser.cs).</summary>
public interface ICurrentUser
{
    Guid Id { get; }
    UserRole Role { get; }
    bool IsAuthenticated { get; }
}
