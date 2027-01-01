# HealthCheckApi — Uptime & API Monitor

A self-hosted **Uptime & API Monitoring** backend built with **ASP.NET Core (.NET 10)**, **PostgreSQL**, and **Entity Framework Core**. Users register HTTP endpoints to watch, a background worker pings them automatically on customizable schedules, and the API exposes check history and uptime analytics—all secured with JWT authentication and strict per-user data isolation.

---

## Key Features

* **User-Scoped Monitoring CRUD:** Register, list, view, and delete monitored endpoints (`MonitoredEndpoint`) with configurable check intervals (15–3600s) and timeouts (1–30s).
* **Automated Background Worker:** A `.NET BackgroundService` (`UptimeCheckWorker`) polls due endpoints using `IServiceScopeFactory` and `IHttpClientFactory`, measures latency with `Stopwatch`, and handles per-endpoint timeouts safely via linked `CancellationTokenSource`.
* **Check History & Uptime Analytics:** Query recent ping logs (`/checks`) and aggregated uptime summaries (`/summary`) including uptime percentage, total/failed checks, average response time, and current status (`Up`, `Down`, or `Pending`).
* **JWT Authentication & Isolation:** Stateless Bearer JWT auth where ownership (`UserId`) is always derived from token claims—never trusted from client payloads.
* **Global Exception Handling:** Centralized `IExceptionHandler` middleware returning RFC 9457 `ProblemDetails` responses without leaking internal stack traces in production.
* **Interactive API Documentation:** Swagger UI configured with Bearer JWT authentication (compatible with Swashbuckle v10 / `Microsoft.OpenApi` v2 on .NET 10).
* **Containerized Setup:** Multi-stage `Dockerfile` and `docker-compose.yml` for one-command deployment with PostgreSQL health checks.

---

## Tech Stack

* **Runtime / Framework:** .NET 10 / ASP.NET Core Web API
* **Database:** PostgreSQL 18 + Entity Framework Core (Code-First Migrations)
* **Background Processing:** `BackgroundService`, `IServiceScopeFactory`, `IHttpClientFactory`
* **Authentication:** JWT Bearer Tokens
* **API Docs:** Swashbuckle (OpenAPI / Swagger UI)
* **Containerization:** Docker & Docker Compose

---

## Architecture Overview

```text
Client (Swagger / curl / Frontend)
        │
        ▼
ASP.NET Core Web API (.NET 10)
 ├── GlobalExceptionHandler (RFC 9457 ProblemDetails)
 ├── JWT Authentication & Authorization Middleware
 ├── MonitorsController (User-scoped CRUD, History & Summary)
 └── UptimeCheckWorker (BackgroundService — polls every 10s)
        │         │
        │         └──► External Target URLs (via IHttpClientFactory)
        ▼
   PostgreSQL 18
    ├── Users
    ├── MonitoredEndpoints (FK -> Users, Cascade Delete)
    └── CheckResults (Indexed on MonitoredEndpointId, CheckedAt)
```

### Key Engineering Decisions
* **Scoped DB Access in a Singleton Worker:** `BackgroundService` is a singleton, while `AppDbContext` is scoped. Creating an explicit scope via `IServiceScopeFactory` on each poll prevents memory leaks and EF Core concurrency issues.
* **Socket Exhaustion Prevention:** Uses named `IHttpClientFactory` clients instead of instantiating `new HttpClient()`.
* **Composite Indexing:** `CheckResults` uses a composite index on `(MonitoredEndpointId, CheckedAt)` to keep history and summary queries fast as logs grow.
* **Safe Time-Series Keys:** `CheckResult.Id` uses `long` (`bigint`) to accommodate high-volume append-only check logs.

---

## API Endpoints

All `/api/monitors` endpoints require a valid JWT Bearer token (`Authorization: Bearer <token>`).

| Method | Endpoint | Description | Query Params |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/monitors` | Create a new monitored endpoint | — |
| `GET` | `/api/monitors` | List all monitors owned by the current user | — |
| `GET` | `/api/monitors/{id}` | Get details for a specific monitor | — |
| `DELETE` | `/api/monitors/{id}` | Delete a monitor and its check history | — |
| `GET` | `/api/monitors/{id}/checks` | Retrieve recent check results | `limit` (1–200, default `20`) |
| `GET` | `/api/monitors/{id}/summary` | Retrieve uptime % and latency stats | `hours` (1–720, default `24`) |

---

## Getting Started

### Option 1: Run with Docker Compose (Recommended)

Ensure **Docker** is installed and running, then execute from the project root:

```bash
docker compose up --build
```

* **API Base URL:** `http://localhost:5104`
* **Swagger UI:** `http://localhost:5104/swagger`
* **PostgreSQL:** `localhost:5433` (`healthcheck_db`)

### Option 2: Run Locally with .NET 10

1. **Prerequisites:** .NET 10 SDK and PostgreSQL running locally on port `5433`.
2. **Apply database migrations:**
   ```bash
   dotnet ef database update
   ```
3. **Run the API:**
   ```bash
   dotnet run
   ```
4. **Open Swagger UI:** Navigate to `http://localhost:5104/swagger`, click **Authorize**, and paste your JWT token to test protected endpoints.

---

## Project Structure

```text
HealthCheckApi/
├── Controllers/
│   └── MonitorsController.cs
├── Data/
│   └── AppDbContext.cs
├── DTOs/
│   └── MonitorDtos.cs
├── Middleware/
│   └── GlobalExceptionHandler.cs
├── Models/
│   ├── MonitoredEndpoint.cs
│   └── CheckResult.cs
├── Services/
│   └── UptimeCheckWorker.cs
├── Dockerfile
├── docker-compose.yml
└── Program.cs
```

---

## Git Workflow

This project follows strict Git best practices:
* Feature-branch workflow (`feat/...`, `chore/...`) with `--no-ff` merges into `main`.
* Conventional Commit messages (`feat:`, `fix:`, `chore:`, `merge:`).

---

## Future Improvements

* [ ] Refresh token rotation and logout revocation.
* [ ] Email / Discord / Slack webhook alerts on status transitions (`Up` → `Down`).
* [ ] Automated unit & integration tests (xUnit + `WebApplicationFactory` + Testcontainers).
* [ ] SSL certificate expiration checks.