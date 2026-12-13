# TeamDesk

A customer support and ticketing platform built like a real SaaS product. Customers report issues, support agents resolve them, managers monitor team performance and admins run the system.

> **Status:** in active development. The project is built one module at a time; see the roadmap below.

## Tech stack

| Layer | Technologies |
|---|---|
| Backend | C#, ASP.NET Core Web API (.NET 10), Entity Framework Core |
| Database | PostgreSQL |
| Frontend | Next.js, React, TypeScript, Tailwind CSS |
| Testing | xUnit |
| DevOps | Docker, GitHub Actions |
| API docs | OpenAPI + Swagger UI |

## Architecture

The backend follows a layered (clean) architecture where dependencies point inwards:

```
TeamDesk.Api            → HTTP endpoints, middleware, configuration
TeamDesk.Application    → business logic and use cases
TeamDesk.Infrastructure → EF Core, PostgreSQL, external services
TeamDesk.Domain         → entities and business rules, no dependencies
```

Planning documents (requirements, ER diagram, API design) are in [`docs/`](docs/).

## Roadmap

- [x] Solution setup, PostgreSQL with Docker, first migration, Swagger, health check
- [ ] Authentication with JWT, roles and permissions
- [ ] Users, teams, categories and SLA administration
- [ ] Tickets with workflow and assignment
- [ ] Comments and attachments
- [ ] Activity log
- [ ] Notifications and email
- [ ] SLA monitoring and escalation (background jobs)
- [ ] Dashboard and reports
- [ ] Next.js frontend
- [ ] Integration tests and CI with GitHub Actions
- [ ] Deployment and demo accounts

## Running locally

Requirements: .NET 10 SDK and Docker Desktop.

```bash
docker compose up -d          # starts PostgreSQL
cd backend
dotnet run --project src/TeamDesk.Api
```

The API applies migrations on startup in development. Swagger UI opens at `http://localhost:5080/swagger`, and the health check is at `http://localhost:5080/health`.

Run the tests:

```bash
cd backend
dotnet test
```
