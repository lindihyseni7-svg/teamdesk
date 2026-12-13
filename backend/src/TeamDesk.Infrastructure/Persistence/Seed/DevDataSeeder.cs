using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Infrastructure.Persistence.Seed;

/// <summary>Creates demo data for local development. Runs only when the users table is empty.</summary>
public class DevDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, IClock clock)
{
    public const string DemoPassword = "Demo123!";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = clock.UtcNow;

        var support = new Team { Name = "Technical Support", Description = "Bugs, errors and technical questions.", CreatedAt = now };
        var billing = new Team { Name = "Billing", Description = "Invoices, payments and subscriptions.", CreatedAt = now };

        var admin = CreateUser("admin@teamdesk.test", "Admin User", UserRole.Admin, null, now);
        var manager = CreateUser("manager@teamdesk.test", "Megi Krasniqi", UserRole.Manager, support, now);
        var agent = CreateUser("agent@teamdesk.test", "Dren Berisha", UserRole.Agent, support, now);
        var billingAgent = CreateUser("billing@teamdesk.test", "Arta Gashi", UserRole.Agent, billing, now);
        var customer = CreateUser("customer@teamdesk.test", "Liridon Hoxha", UserRole.Customer, null, now);

        db.Teams.AddRange(support, billing);
        db.Users.AddRange(admin, manager, agent, billingAgent, customer);
        db.Categories.AddRange(
            new Category { Name = "Technical issue", DefaultTeam = support },
            new Category { Name = "Account & login", DefaultTeam = support },
            new Category { Name = "Billing", DefaultTeam = billing },
            new Category { Name = "Other" });

        await db.SaveChangesAsync(cancellationToken);

        // Team and manager point at each other, so the manager is linked in a second save.
        support.ManagerId = manager.Id;
        await db.SaveChangesAsync(cancellationToken);
    }

    private User CreateUser(string email, string fullName, UserRole role, Team? team, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        FullName = fullName,
        Role = role,
        Team = team,
        CreatedAt = now,
        PasswordHash = passwordHasher.Hash(DemoPassword)
    };
}
