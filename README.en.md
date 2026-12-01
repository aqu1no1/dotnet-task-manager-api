<div align="center">
  <img src="docs/assets/task-manager-icon-animated.svg" width="110" alt="Task Manager" />

  # Task Manager — API

  🇧🇷 [Português](README.md) · 🇺🇸 **English**

  REST API to create, track and archive tasks with priority, due date and status.

  [![CI](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml/badge.svg)](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml)
</div>

## About

Backend of Task Manager, used by the [Angular front end](https://github.com/aqu1no1/angular-task-manager-web). Each task has a title, a description, a priority (`Low`, `Medium`, `High`) and an optional due date; it starts pending and ends completed or cancelled. Completed tasks can be archived, and a task past its due date that is not finished shows as overdue.

**Stack:** `C#` · `ASP.NET Core 10` · `Entity Framework Core 10` · `PostgreSQL 17` · `xUnit` · `Docker Compose` · `OpenAPI` · `Scalar`

## Architecture

```mermaid
flowchart LR
    Web["Angular front end"] -- "HTTP JSON" --> Controller["TasksController<br/>/api/tasks"]
    Dev["Developer"] -. "Scalar at /scalar" .-> Controller

    subgraph API["TaskManager.Api · ASP.NET Core 10"]
        Controller --> Service["TaskService"]
        Service --> Domain["TaskItem<br/>rules RN01–RN06"]
        Service --> Context["TaskManagerDbContext<br/>EF Core"]
        Domain -. "rule exception" .-> Errors["ApiExceptionHandler<br/>ProblemDetails"]
    end

    Context -- "Npgsql" --> DB[("PostgreSQL 17")]
```

```mermaid
sequenceDiagram
    participant Client as Front end
    participant API as TasksController
    participant Service as TaskService
    participant Domain as TaskItem
    participant Database as PostgreSQL
    Client->>API: PATCH /api/tasks/{id}/status
    API->>Service: ChangeStatusAsync(id, status)
    Service->>Database: Load the task
    Database-->>Service: Task or nothing
    alt task does not exist
        API-->>Client: 404 Not Found
    else transition allowed
        Service->>Domain: TransitionTo(status)
        Service->>Database: SaveChanges
        API-->>Client: 200 OK with the task
    else transition not allowed
        Domain-->>API: BusinessRuleException
        API-->>Client: 409 Conflict (ProblemDetails)
    end
```

The controller validates the DTO and calls the service, which applies the rule in `TaskItem` and saves through EF Core. Layers and decisions are described in [Architecture](docs/arquitetura.md) (pt-BR).

### Status flow

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Pending: POST /api/tasks
    Pending --> InProgress
    Pending --> Completed
    Pending --> Cancelled
    InProgress --> Completed
    InProgress --> Cancelled
    Cancelled --> [*]

    state "Completed + IsArchived" as Archived
    Completed --> Archived: POST /archive
    Archived --> Completed: POST /unarchive
```

Archiving is not a status: it is the `IsArchived` flag, allowed only on completed tasks, and an archived task does not change until it is unarchived. Any transition outside the diagram, including to the same status, returns `409 Conflict`.

## Endpoints

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/tasks` | Lists tasks with pagination, search, filters (status, priority, overdue, archived) and sorting |
| `GET` | `/api/tasks/summary` | Counts by status, overdue and archived |
| `GET` | `/api/tasks/{id}` | Gets a task |
| `POST` | `/api/tasks` | Creates a task |
| `PUT` | `/api/tasks/{id}` | Edits title, description, priority and due date |
| `PATCH` | `/api/tasks/{id}/status` | Changes the status |
| `POST` | `/api/tasks/{id}/archive` | Archives a completed task |
| `POST` | `/api/tasks/{id}/unarchive` | Unarchives a task |
| `DELETE` | `/api/tasks/{id}` | Deletes a task that is not archived |

> Errors use `ProblemDetails`: `400` for invalid data, `404` for an unknown task and `409` for a business rule. In development, the OpenAPI contract is at `/openapi/v1.json` and the interactive [Scalar](https://scalar.com) reference at `/scalar`. There are request examples in `src/TaskManager.Api/TaskManager.Api.http`.

## Getting started

```bash
cp .env.example .env          # set POSTGRES_PASSWORD
docker compose up -d db
dotnet restore
ConnectionStrings__DefaultConnection='Host=localhost;Port=5433;Database=task_manager_db;Username=task_manager;Password=your_local_password' \
  dotnet run --project src/TaskManager.Api
```

> Requirements: .NET SDK 10 and Docker Compose. ASP.NET Core does not read `.env`, so the connection string goes in the environment. The `Makefile` shortcuts are listed in [.NET workflow](docs/workflow-dotnet.md) (pt-BR).

## Documentation

The pages in `docs/` are in Portuguese.

| Page | Contents |
| --- | --- |
| [Architecture](docs/arquitetura.md) | Layers, business rules, MVP decisions and HTTP contract |
| [.NET workflow](docs/workflow-dotnet.md) | Running locally, `make`, migrations and the change cycle |
| [Test cases](docs/casos-de-teste.md) | Cases CT-01 to CT-38 and the xUnit tests that cover them |
| [CI and releases](docs/ci-releases.md) | Pipelines, tests in CI, manual release and branch protection |
| [Changelog](CHANGELOG.md) | Version history |

## References

- [ASP.NET Core — Documentation](https://learn.microsoft.com/aspnet/core/)
- [Entity Framework Core — Documentation](https://learn.microsoft.com/ef/core/)
- [Npgsql EF Core Provider](https://www.npgsql.org/efcore/)
- [PostgreSQL 17 — Documentation](https://www.postgresql.org/docs/17/)
- [Scalar — ASP.NET Core](https://scalar.com/products/api-references/integrations/aspnetcore/integration)
- [Mermaid — Diagrams](https://mermaid.js.org/intro/)
- [Task Manager design](https://github.com/aqu1no1/designs/tree/main/task-manager)
