using Microsoft.Extensions.DependencyInjection;
using TeamDesk.Application.SlaPolicies;

namespace TeamDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISlaPolicyService, SlaPolicyService>();
        return services;
    }
}
