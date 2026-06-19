# Issue Tracking System

A production-style issue tracking system built with ASP.NET Core 10 (backend) and Angular (frontend).

## Architecture Overview

```
Browser (Angular SPA)
    │  HTTP + JWT
    ▼
ASP.NET Core 10 Web API
    ├── Controllers  — HTTP surface (Auth, Issues, Users, Dashboard)
    ├── Services     — Business logic
    ├── Repositories — Data access (EF Core)
    ├── Middleware   — Global error handling
    └── Data         — AppDbContext, DbSeeder
         │
         ▼
    SQL Server
```

## Prerequisites

- .NET 10 SDK
- SQL Server (local or Docker)
- Node.js 18+ (for Angular frontend)
- Angular CLI (`npm install -g @angular/cli`)

## Configuration

All secrets must be provided via environment variables or `appsettings.Development.json` (never committed to source control in production).

| Key | Description |
|-----|-------------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Jwt:Key` | Secret signing key (min 32 chars) |
| `Jwt:Issuer` | Token issuer identifier |
| `Jwt:Audience` | Token audience identifier |
| `Jwt:ExpirationMinutes` | Token lifetime in minutes |

## Setup

```bash
# 1. Clone the repository
git clone <repo-url>
cd issue-tracking-system

# 2. Set your JWT key via environment variable (or edit appsettings.Development.json)
$env:Jwt__Key = "your-secret-key-min-32-characters-long"

# 3. Run EF Core migrations
dotnet ef database update --project IssueTracker.API

# 4. Start the API
dotnet run --project IssueTracker.API
```

## Database Migrations

```bash
# Add a new migration
dotnet ef migrations add <MigrationName> --project IssueTracker.API

# Apply migrations to the database
dotnet ef database update --project IssueTracker.API

# Revert the last migration
dotnet ef migrations remove --project IssueTracker.API
```

The application automatically applies pending migrations and seeds initial data on startup.

## API Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/api/auth/register` | None | Register new user |
| POST | `/api/auth/login` | None | Login, receive JWT |
| GET | `/api/issues` | Any | Get issues (Admin: all; User: assigned) |
| GET | `/api/issues/{id}` | Any | Get issue by ID |
| GET | `/api/issues/status/{status}` | Any | Get issues by status |
| GET | `/api/issues/assigned/{userId}` | Admin | Get issues by assigned user |
| POST | `/api/issues` | Any | Create issue |
| PUT | `/api/issues/{id}` | Any | Update issue |
| DELETE | `/api/issues/{id}` | Admin | Delete issue |
| GET | `/api/users` | Admin | Get all users |
| GET | `/api/users/{id}` | Admin | Get user by ID |
| PUT | `/api/users/{id}` | Admin | Update user |
| DELETE | `/api/users/{id}` | Admin | Delete user |
| GET | `/api/dashboard` | Any | Get issue count statistics |

Swagger UI is available at `/swagger` when running in Development mode.

## Running Tests

```bash
# Backend tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# View coverage report
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage"
```

## Screenshots

<!-- Login page screenshot -->
<!-- Register page screenshot -->
<!-- Dashboard screenshot -->
<!-- Issue List screenshot -->
<!-- Create Issue screenshot -->
<!-- Edit Issue screenshot -->
<!-- User Management screenshot -->
