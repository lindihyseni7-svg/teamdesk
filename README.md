# TeamDesk

A customer support and ticketing platform built like a real SaaS product. Customers report issues, support agents resolve them, managers monitor team performance and admins run the system.

> **Status:** feature complete. Runs locally with one Docker command; see [Quick start](#quick-start).

## Tech stack

| Layer | Technologies |
|---|---|
| Backend | C#, ASP.NET Core Web API (.NET 10), Entity Framework Core |
| Database | PostgreSQL |
| Frontend | Next.js, React, TypeScript, Tailwind CSS |
| Testing | xUnit, WebApplicationFactory, Testcontainers (real PostgreSQL), 91 tests |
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

## Features

- **Customers** open tickets with attachments, follow the conversation and confirm or reopen solutions
- **Agents** claim tickets from their team queue, reply, write internal notes and resolve tickets
- **Managers** assign work, change priorities and see a dashboard with SLA compliance and agent performance
- **Admins** manage users, teams, categories, SLA policies and read the global activity log
- **SLA tracking**: deadlines per priority, automatic escalation of overdue tickets, auto-close of resolved tickets after 3 days
- **Notifications**: in-app bell plus emails sent reliably through an outbox table and a background job
- **Ticket workflow** enforced on the server: Open → In progress → Resolved → Closed, with reopen and close reasons
- Optimistic concurrency (PostgreSQL `xmin`), so two agents cannot overwrite each other's changes

## Security highlights

- Short-lived JWT access tokens (15 min) and rotating refresh tokens in an httpOnly cookie
- Refresh token reuse detection: a reused token revokes every session of that user
- Passwords hashed with PBKDF2 (ASP.NET Core Identity hasher), refresh tokens stored as SHA-256 hashes
- Permission-based authorization: endpoints require permissions, roles map to permissions in one place
- Rate limiting on login and registration, consistent ProblemDetails error responses
- Customers only see their own tickets; other tickets return 404 so their existence is not revealed
- File uploads limited by size and extension, stored outside the web root, internal-note files hidden from customers
- Containers run as non-root users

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
- [x] Next.js frontend
- [x] Integration tests and CI with GitHub Actions
- [x] Docker setup for the whole application
- [ ] Public demo deployment

## Quick start

Requirements: Docker Desktop.

```bash
docker compose --profile app up --build
```

| URL | What |
|---|---|
| http://localhost:3000 | TeamDesk (use the demo account buttons on the login page) |
| http://localhost:8025 | Mailpit, shows every email the app sends |
| http://localhost:5080/health | API health check |

## Development setup

Requirements: .NET 10 SDK, Node.js 22 and Docker Desktop.

```bash
docker compose up -d                                   # PostgreSQL + Mailpit only
cd backend && dotnet run --project src/TeamDesk.Api    # API on http://localhost:5080
cd frontend && npm install && npm run dev              # app on http://localhost:3000
```

In development the API applies migrations on startup and serves Swagger UI at `http://localhost:5080/swagger`.

### Demo accounts (development)

| Role | Email | Password |
|---|---|---|
| Admin | admin@teamdesk.test | Demo123! |
| Manager | manager@teamdesk.test | Demo123! |
| Agent | agent@teamdesk.test | Demo123! |
| Customer | customer@teamdesk.test | Demo123! |

The API seeds 8 users, 2 teams and 40 realistic tickets from the last 30 days on first start.

In Swagger, call `POST /api/auth/login`, copy the `accessToken`, click **Authorize** and paste it.

Run the tests (the integration tests start PostgreSQL in Docker):

```bash
cd backend
dotnet test
```

GitHub Actions runs the backend tests and the frontend lint and build on every push.
