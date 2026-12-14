using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Infrastructure.Common;
using TeamDesk.Infrastructure.Email;
using TeamDesk.Infrastructure.Identity;
using TeamDesk.Infrastructure.Jobs;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.Infrastructure.Persistence.Seed;
using TeamDesk.Infrastructure.Storage;

namespace TeamDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.")
            .ValidateOnStart();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, TokenService>();

        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        // Background jobs can be switched off (the integration tests do that) with "Jobs:Enabled": false.
        if (configuration.GetValue("Jobs:Enabled", true))
        {
            services.AddHostedService<EmailOutboxJob>();
            services.AddHostedService<SlaMonitorJob>();
            services.AddHostedService<AutoCloseJob>();
        }

        services.AddScoped<DevDataSeeder>();

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
