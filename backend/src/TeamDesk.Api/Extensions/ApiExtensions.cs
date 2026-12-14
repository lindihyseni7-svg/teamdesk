using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Api.Infrastructure;
using TeamDesk.Api.OpenApi;
using TeamDesk.Application.Common;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.Infrastructure.Persistence.Seed;

namespace TeamDesk.Api.Extensions;

public static class ApiExtensions
{
    /// <summary>Controllers, JSON settings, error handling, Swagger and CORS.</summary>
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

        services.Configure<AppOptions>(configuration.GetSection(AppOptions.SectionName));

        var frontendUrl = configuration[$"{AppOptions.SectionName}:FrontendUrl"] ?? "http://localhost:3000";
        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(frontendUrl)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        return services;
    }

    /// <summary>Swagger UI at /swagger. Only while developing.</summary>
    public static void UseSwaggerDocs(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "TeamDesk API v1");
            options.DocumentTitle = "TeamDesk API";
        });
    }

    /// <summary>
    /// Creates or updates the tables (migrations) and adds the demo data if the database is empty.
    /// Runs in development, and in Docker when "Database:SetupOnStartup" is true.
    /// </summary>
    public static async Task SetupDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync();
    }
}
