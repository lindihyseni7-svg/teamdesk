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

Planning and module-by-module documentation (in Albanian) is in [`docs/`](docs/).

## Security highlights

- Short-lived JWT access tokens (15 min) and rotating refresh tokens in an httpOnly cookie
- Refresh token reuse detection: a reused token revokes every session of that user
- Passwords hashed with PBKDF2 (ASP.NET Core Identity hasher), refresh tokens stored as SHA-256 hashes
- Permission-based authorization: endpoints require permissions, roles map to permissions in one place
- Rate limiting on login and registration, consistent ProblemDetails error responses

## Roadmap

- [x] Solution setup, PostgreSQL with Docker, first migration, Swagger, health check
- [x] Authentication with JWT, refresh tokens, roles and permissions
- [x] Users, teams, categories and SLA administration
- [x] Tickets with workflow and assignment
- [x] Comments and attachments
- [x] Activity log
- [x] Notifications and email (outbox pattern)
- [x] SLA monitoring and escalation (background jobs)
- [x] Dashboard and reports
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

### Demo accounts (development)

| Role | Email | Password |
|---|---|---|
| Admin | admin@teamdesk.test | Demo123! |
| Manager | manager@teamdesk.test | Demo123! |
| Agent | agent@teamdesk.test | Demo123! |
| Customer | customer@teamdesk.test | Demo123! |

The API seeds 8 users, 2 teams and 40 realistic tickets from the last 30 days on first start.

In Swagger, call `POST /api/auth/login`, copy the `accessToken`, click **Authorize** and paste it.

Run the tests:

```bash
cd backend
dotnet test
```
