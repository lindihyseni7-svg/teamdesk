namespace TeamDesk.Application.SlaPolicies;

public interface ISlaPolicyService
{
    Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken);
}
