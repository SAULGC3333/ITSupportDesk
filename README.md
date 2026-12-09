# IT Support Desk

[Español](README.es.md)

A full-stack help-desk ticketing system: **ASP.NET Core 10 minimal API** + **React 19 / TypeScript** + **SQLite (EF Core)**, with cookie authentication, role-based permissions, server-side pagination, and a per-ticket audit trail.

[![CI](https://github.com/SAULGC3333/ITSupportDesk/actions/workflows/ci.yml/badge.svg)](https://github.com/SAULGC3333/ITSupportDesk/actions/workflows/ci.yml)

![Dashboard](docs/screenshots/02-dashboard.png)

## Features

- **Ticket management** — create, edit, change status, search and filter (status / priority), delete.
- **Server-side pagination** — filtering, searching and counting happen in the database; the dashboard counters are global and independent of the current page or filters.
- **Audit trail** — every create / edit / status change / delete is recorded with *who*, *what changed* (old → new values) and *when*. History survives ticket deletion.
- **Authentication & roles** — `Administrador` and `Técnico`. Only administrators can delete tickets and manage users; this is enforced on the server, and the UI hides what the current role cannot do.
- **User management** (admin) — create and delete accounts, with guards against deleting yourself or the last admin.
- **Polished UI** — modal dialogs (native `<dialog>`), toast notifications, colored priority badges, responsive layout down to phone width.

## Tech stack

| Layer | Technology |
|---|---|
| API | ASP.NET Core 10 (minimal APIs), EF Core 10, SQLite |
| Auth | Cookie authentication (HttpOnly, SameSite=Strict), PBKDF2-SHA256 password hashing |
| Frontend | React 19, TypeScript, Vite |
| API tests | xUnit + `WebApplicationFactory` (real HTTP pipeline, real SQLite file per test class) |
| Frontend tests | Vitest + Testing Library |
| CI / delivery | GitHub Actions, multi-stage Dockerfile |

## Getting started

### Demo accounts

`docker compose up` and `dotnet run` start in **demo mode**: two ready-to-use accounts and 12 sample tickets, so you can try both roles right away.

| Role | User | Password |
|---|---|---|
| Administrador (full access) | `admin` | `Demo-Admin-2026` |
| Técnico (cannot delete tickets or manage users) | `tecnico` | `Demo-Tecnico-2026` |

> These passwords are public on purpose and only apply in demo mode. Without it (`Seed__DemoAccounts` unset), the app generates **random passwords printed once in the console**, or you can set your own with `Seed__AdminPassword` / `Seed__TechnicianPassword`. Never run a real deployment in demo mode.

### Option A — Docker

```bash
docker compose up --build
```

Open <http://localhost:8080> and sign in with a demo account. To run with random passwords instead, set `Seed__DemoAccounts: "false"` in `docker-compose.yml` and read them from `docker compose logs app`.

### Option B — Local development (hot reload)

Requirements: .NET 10 SDK and Node 22+.

```bash
# terminal 1 — API on http://localhost:5251
dotnet run --project api

# terminal 2 — web on http://localhost:5173 (proxies /api to the API)
cd web
npm install
npm run dev
```

The database file (`itsupportdesk.db`) is created and migrated automatically on first run. `dotnet run` uses the `http` launch profile, which enables demo mode (accounts above plus sample tickets). To start without demo data, remove the `Seed__*` variables from `api/Properties/launchSettings.json`.

If you already ran the app before, delete `api/itsupportdesk.db*` once so the demo accounts are created: seeding only happens when the database has no users.

### Option C — Single process (production-like)

```bash
cd web && npm install && npm run build   # outputs to api/wwwroot
cd .. && dotnet run --project api        # API serves the built UI on http://localhost:5251
```

(Demo accounts apply here too, via the launch profile.)

## Roles & permissions

| Action | Técnico | Administrador |
|---|:---:|:---:|
| Sign in, view tickets and history | ✅ | ✅ |
| Create / edit tickets, change status | ✅ | ✅ |
| Delete tickets | ❌ (403) | ✅ |
| List / create / delete users | ❌ (403) | ✅ |

## API overview

| Method | Route | Access | Notes |
|---|---|---|---|
| POST | `/api/auth/login` · `/api/auth/logout` | public / any | Login is throttled (5 failures → 5 min lock) |
| GET | `/api/auth/me` · `/api/meta` | signed in | `meta` publishes valid categories, priorities, statuses and roles |
| GET | `/api/tickets?page&pageSize&search&status&priority` | signed in | Paginated; returns `items`, `total`, `totalPages` and global `stats` |
| POST · PUT | `/api/tickets` · `/api/tickets/{id}` | signed in | Validated; changes are logged |
| PATCH | `/api/tickets/{id}/status` | signed in | |
| GET | `/api/tickets/{id}/history` | signed in | Works for deleted tickets too |
| DELETE | `/api/tickets/{id}` | **admin** | |
| GET · POST · DELETE | `/api/users` · `/api/users/{id}` | **admin** | |

## Project structure

```
api/                      ASP.NET Core API
  Endpoints/              Auth, Tickets, Users, Meta (one file per area)
  Domain/                 Entities and roles
  Data/                   DbContext, EF migrations, startup initializer / seeding
  Security/               Password hashing, login throttle
  Validation/             Input validation rules
  Services/               Audit-trail helper
web/                      React + TypeScript (Vite)
  src/api/                Typed API client (handles expired sessions in one place)
  src/components/         UI components and their tests
  src/pages/              Login and Dashboard
tests/                    xUnit integration + unit tests
.github/workflows/        CI pipeline
```

## Design decisions

- **Server is the source of truth.** Permissions, validation, pagination and the list of allowed values (`/api/meta`) all live in the API; the UI never duplicates business rules.
- **Audit history has no foreign key to tickets on purpose**, so deleting a ticket does not erase the record of who deleted it.
- **Search treats `%` and `_` literally** (escaped `LIKE`), so users cannot inject wildcards.
- **Login does constant-time work for unknown users** (verifies against a dummy hash) and returns the same error for "unknown user" and "wrong password", so accounts cannot be enumerated.
- **XSS:** React escapes all rendered ticket content; a test asserts that `<img onerror=…>` in a ticket renders as text.
- **Migrations are applied at startup** (`Database.MigrateAsync`), and CI fails if the model changes without a matching migration.

## Tests

```bash
dotnet test                 # 47 API tests (auth, permissions, validation, pagination, history, seeding, security)
cd web && npm test          # 19 frontend tests (components, API client, login)
```

API tests boot the real application through `WebApplicationFactory` and talk to it over HTTP, so they exercise routing, authorization, cookies, EF Core and SQLite together.

## Database migrations

```bash
dotnet tool restore
dotnet dotnet-ef migrations add <Name> --project api --output-dir Data/Migrations
```

## Known limitations

- **SQLite** is a good fit for a single instance; a multi-instance deployment would move to PostgreSQL / SQL Server.
- **Login throttling is in memory**, so it resets on restart and is not shared across instances (a distributed cache would fix this).
- **No CSRF token**: protection relies on `SameSite=Strict` cookies, which is sufficient for same-site deployment but worth hardening for cross-site setups.
- There is no password-change or account-disable flow yet.

## Screenshots

| | |
|---|---|
| ![Login](docs/screenshots/01-login.png) | ![Edit ticket](docs/screenshots/03-edit-modal.png) |
| ![History](docs/screenshots/04-history.png) | ![Confirm delete](docs/screenshots/05-confirm-delete.png) |
| ![User management](docs/screenshots/06-users.png) | ![Technician view (no delete, no users)](docs/screenshots/07-technician-view.png) |

<img src="docs/screenshots/08-mobile.png" alt="Mobile layout" width="260">
