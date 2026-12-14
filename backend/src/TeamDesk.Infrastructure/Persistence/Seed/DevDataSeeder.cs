using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;
using TeamDesk.Domain.Enums;

namespace TeamDesk.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo data for local development and for the live demo:
/// users for every role, two teams, categories and ~40 tickets from the last 30 days.
/// Each part runs only if its table is still empty.
/// </summary>
public class DevDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, IClock clock)
{
    public const string DemoPassword = "Demo123!";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(cancellationToken))
        {
            await SeedUsersAndTeamsAsync(cancellationToken);
        }

        if (!await db.Tickets.AnyAsync(cancellationToken))
        {
            await SeedTicketsAsync(cancellationToken);
        }
    }

    private async Task SeedUsersAndTeamsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var support = new Team { Name = "Technical Support", Description = "Bugs, errors and technical questions.", CreatedAt = now };
        var billing = new Team { Name = "Billing", Description = "Invoices, payments and subscriptions.", CreatedAt = now };

        var manager = CreateUser("manager@teamdesk.test", "Megi Krasniqi", UserRole.Manager, support);

        db.Teams.AddRange(support, billing);
        db.Users.AddRange(
            CreateUser("admin@teamdesk.test", "Admin User", UserRole.Admin, null),
            manager,
            CreateUser("agent@teamdesk.test", "Dren Berisha", UserRole.Agent, support),
            CreateUser("agent2@teamdesk.test", "Blerta Morina", UserRole.Agent, support),
            CreateUser("billing@teamdesk.test", "Arta Gashi", UserRole.Agent, billing),
            CreateUser("customer@teamdesk.test", "Liridon Hoxha", UserRole.Customer, null),
            CreateUser("customer2@teamdesk.test", "Erza Shala", UserRole.Customer, null),
            CreateUser("customer3@teamdesk.test", "Besnik Kelmendi", UserRole.Customer, null));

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

    private async Task SeedTicketsAsync(CancellationToken cancellationToken)
    {
        var random = new Random(42); // same "random" data on every machine
        var now = clock.UtcNow;

        var customers = await db.Users.Where(u => u.Role == UserRole.Customer).ToListAsync(cancellationToken);
        var agents = await db.Users.Where(u => u.Role == UserRole.Agent).ToListAsync(cancellationToken);
        var categories = await db.Categories.ToDictionaryAsync(c => c.Name, cancellationToken);
        var slaPolicies = await db.SlaPolicies.ToDictionaryAsync(s => s.Priority, cancellationToken);

        // 40 creation times in the last 30 days, oldest first, so ticket numbers follow the dates.
        var creationTimes = Enumerable.Range(0, 40)
            .Select(_ => now.AddDays(-random.Next(0, 30)).AddHours(-random.Next(0, 23)).AddMinutes(-random.Next(0, 59)))
            .Order()
            .ToList();

        for (var i = 0; i < creationTimes.Count; i++)
        {
            var template = DemoTicketTemplates.All[i % DemoTicketTemplates.All.Length];
            var category = categories[template.Category];
            var customer = customers[random.Next(customers.Count)];
            var createdAt = creationTimes[i];

            var ticket = new Ticket
            {
                Id = Guid.NewGuid(),
                Title = template.Title,
                Description = template.Description,
                Priority = template.Priority,
                Category = category,
                CustomerId = customer.Id,
                TeamId = category.DefaultTeamId,
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            };
            ticket.ApplySla(slaPolicies[template.Priority]);
            db.Tickets.Add(ticket);

            // Saved one by one, so the database sequence gives the numbers in date order.
            await db.SaveChangesAsync(cancellationToken);
            AddActivity(ticket, customer.Id, ActivityAction.Created, null, ticket.Title, createdAt);

            // Older tickets are further along the workflow, the newest ones are still open.
            var ageInDays = (now - createdAt).TotalDays;
            if (ageInDays < 1 && random.Next(2) == 0)
            {
                continue; // brand new and unassigned
            }

            var teamAgents = agents.Where(a => a.TeamId == ticket.TeamId).ToList();
            var agent = teamAgents.Count > 0 ? teamAgents[random.Next(teamAgents.Count)] : agents[0];
            var assignedAt = createdAt.AddMinutes(random.Next(10, 240));
            if (assignedAt > now)
            {
                continue;
            }

            ticket.AssigneeId = agent.Id;
            ticket.TeamId = agent.TeamId;
            ticket.Status = TicketStatus.InProgress;
            ticket.FirstRespondedAt = assignedAt.AddMinutes(random.Next(5, 120));
            AddActivity(ticket, agent.Id, ActivityAction.Assigned, null, agent.FullName, assignedAt);
            AddComment(ticket, agent.Id, DemoTicketTemplates.AgentReplies[random.Next(2)], ticket.FirstRespondedAt.Value);

            if (ageInDays > 2)
            {
                // Most tickets are solved in time, some are late (they make the SLA chart interesting).
                var hoursToSolve = random.Next(1, (int)(ticket.ResolutionDueAt - createdAt).TotalHours + 12);
                var resolvedAt = createdAt.AddHours(hoursToSolve);

                if (resolvedAt < now)
                {
                    ticket.Status = TicketStatus.Resolved;
                    ticket.ResolvedAt = resolvedAt;
                    AddComment(ticket, agent.Id, DemoTicketTemplates.AgentReplies[2 + random.Next(2)], resolvedAt);
                    AddActivity(ticket, agent.Id, ActivityAction.StatusChanged, "InProgress", "Resolved", resolvedAt);

                    if (ageInDays > 5)
                    {
                        ticket.Status = TicketStatus.Closed;
                        ticket.ClosedAt = resolvedAt.AddHours(random.Next(1, 48));
                        AddComment(ticket, customer.Id, DemoTicketTemplates.CustomerReplies[0], ticket.ClosedAt.Value);
                        AddActivity(ticket, customer.Id, ActivityAction.StatusChanged, "Resolved", "Closed", ticket.ClosedAt.Value);
                    }
                }
            }

            ticket.UpdatedAt = ticket.ClosedAt ?? ticket.ResolvedAt ?? ticket.FirstRespondedAt ?? createdAt;
            ticket.IsEscalated = ticket.IsOverdue(now);
            ticket.EscalatedAt = ticket.IsEscalated ? ticket.ResolutionDueAt : null;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private void AddComment(Ticket ticket, Guid authorId, string body, DateTime createdAt) =>
        db.Comments.Add(new Comment { Id = Guid.NewGuid(), Ticket = ticket, AuthorId = authorId, Body = body, CreatedAt = createdAt });

    private void AddActivity(Ticket ticket, Guid actorId, ActivityAction action, string? oldValue, string? newValue, DateTime at) =>
        db.ActivityLogs.Add(new ActivityLog { Ticket = ticket, ActorId = actorId, Action = action, OldValue = oldValue, NewValue = newValue, CreatedAt = at });

    private User CreateUser(string email, string fullName, UserRole role, Team? team) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        FullName = fullName,
        Role = role,
        Team = team,
        CreatedAt = clock.UtcNow,
        PasswordHash = passwordHasher.Hash(DemoPassword)
    };
}
