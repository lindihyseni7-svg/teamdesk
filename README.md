# TeamDesk

![CI](https://github.com/lindihyseni7-svg/teamdesk/actions/workflows/ci.yml/badge.svg)

A customer support and ticketing platform built like a real SaaS product. Customers report problems as tickets, support agents solve them, managers watch deadlines and team performance, and admins set up the system.

It runs locally with one command (`docker compose up --build`) and comes with demo accounts and realistic demo data.

![Manager dashboard](docs/screenshots/1-manager-dashboard.png)

## Screenshots

| | |
|---|---|
| **Ticket list (agent)**: filters, status and priority badges, escalated tickets | **Ticket details**: conversation, internal note, SLA timers, activity log |
| ![Agent ticket list](docs/screenshots/2-agent-tickets.png) | ![Ticket details](docs/screenshots/3-ticket-details.png) |
| **Sign in**: one click demo accounts for every role | **User management (admin)** |
| ![Sign in](docs/screenshots/4-login.png) | ![Admin users](docs/screenshots/5-admin-users.png) |

The REST API is documented with OpenAPI and Swagger UI ([screenshot](docs/screenshots/6-swagger.png)).

## Tech stack

| Layer | Technologies |
|---|---|
| Backend | C#, ASP.NET Core Web API (.NET 10), Entity Framework Core |
| Database | PostgreSQL |
| Frontend | Next.js, React, TypeScript, Tailwind CSS |
| Testing | xUnit, WebApplicationFactory, Testcontainers (real PostgreSQL), 91 tests |
| DevOps | Docker, GitHub Actions |
| API docs | OpenAPI + Swagger UI |

## Project structure

One backend project with plain folders, one frontend app:

```
backend/TeamDesk.Api/
  Controllers/   HTTP endpoints (thin, they call a service)
  Services/      business logic, one service per feature, JWT, background jobs
  Entities/      database tables as C# classes, ticket workflow rules
  Dtos/          request and response shapes, with validation attributes
  Data/          EF Core DbContext, migrations, demo data
  Common/        permissions per role, errors, settings
backend/TeamDesk.Tests/   unit and integration tests
frontend/src/
  app/           pages (folder = URL)
  components/    page parts, ui.tsx holds the small building blocks
  lib/           API client, auth, types
```

The browser only talks to the frontend (`localhost:3000`), which forwards `/api/*` to the backend.
Documentation (in Albanian) with a 5-minute overview and a map of where each feature lives is in [`docs/`](docs/).

## Features

- **Customers** open tickets with attachments, follow the conversation and confirm or reopen solutions
- **Agents** claim tickets from their team queue, reply, write internal notes and resolve tickets
- **Managers** assign work, change priorities and see a dashboard with SLA compliance and agent performance
- **Admins** manage users, teams, categories, SLA policies and read the global activity log
- **SLA tracking**: deadlines per priority, automatic escalation of overdue tickets, auto-close of resolved tickets after 3 days
- **Notifications**: in-app bell plus emails sent reliably through an outbox table and a background job
- **Ticket workflow** enforced on the server: Open → In progress → Resolved → Closed, with reopen and close reasons
- **Built-in onboarding**: a role-specific "what you can do" guide on the dashboard, a short tip on every page and a Help page, so first-time users know where to start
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
docker compose up --build
```

Open **http://localhost:3000** and use one of the demo account buttons on the login page. Emails are written to the API log (`docker logs teamdesk-api`).

## Development setup

Requirements: .NET 10 SDK, Node.js 22 and Docker Desktop.

```bash
docker compose up -d postgres                       # database only
cd backend && dotnet run --project TeamDesk.Api     # API on http://localhost:5080 (Swagger at /swagger)
cd frontend && npm install && npm run dev           # app on http://localhost:3000
```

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
