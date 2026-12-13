using TeamDesk.Domain.Enums;

namespace TeamDesk.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid Id { get; }
    UserRole Role { get; }
    bool IsAuthenticated { get; }
}
