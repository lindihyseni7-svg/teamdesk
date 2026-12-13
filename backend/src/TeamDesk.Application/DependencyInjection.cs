using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TeamDesk.Application.Auth;
using TeamDesk.Application.SlaPolicies;

namespace TeamDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISlaPolicyService, SlaPolicyService>();

        return services;
    }
}
