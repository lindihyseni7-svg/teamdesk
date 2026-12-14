using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamDesk.Infrastructure.Persistence;
using TeamDesk.Infrastructure.Persistence.Seed;
using Testcontainers.PostgreSql;

namespace TeamDesk.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the real API in memory, with a real PostgreSQL database in a Docker container.
/// The container starts once and every test class in the "api" collection shares it.
/// </summary>
public class TeamDeskApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly string _uploadsFolder = Path.Combine(Path.GetTempPath(), $"teamdesk-tests-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789-abcdefghij");
        builder.UseSetting("Jobs:Enabled", "false");            // no background jobs during tests
        builder.UseSetting("RateLimiting:AuthPermitLimit", "1000"); // tests log in many times
        builder.UseSetting("Storage:RootPath", _uploadsFolder);
    }

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        // Same as in development: create the tables and add the demo users and tickets.
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync();
    }

    // xUnit calls this after the last test. (WebApplicationFactory has its own DisposeAsync, so this one is explicit.)
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        if (Directory.Exists(_uploadsFolder)) Directory.Delete(_uploadsFolder, recursive: true);
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<TeamDeskApiFactory>;
