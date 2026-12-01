<div align="center">
  <img src="docs/assets/task-manager-icon-animated.svg" width="110" alt="Task Manager" />

  # Task Manager — API

  API REST para criar, acompanhar e arquivar tarefas com prioridade, prazo e status.

  [![CI](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml/badge.svg)](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml)
</div>

## Sobre

Backend do Task Manager, consumido pelo [front-end em Angular](https://github.com/aqu1no1/angular-task-manager-web). Cada tarefa tem título, descrição, prioridade (`Low`, `Medium`, `High`) e prazo opcional. Ela começa como pendente, pode passar a em andamento e termina concluída ou cancelada. As concluídas podem ser arquivadas, e uma tarefa que passa do prazo sem terminar fica marcada como atrasada.

**Tecnologias:** `C#` · `ASP.NET Core 10` · `Entity Framework Core 10` · `PostgreSQL 17` · `Docker Compose` · `OpenAPI` · `Scalar`

## Visão do sistema

```mermaid
flowchart LR
    web["Front-end Angular<br/>angular-task-manager-web"]
    dev["Desenvolvedor<br/>Scalar em /scalar"]

    subgraph api["TaskManager.Api · ASP.NET Core 10"]
        direction LR
        ctrl["TasksController<br/>/api/tasks"]
        err["ApiExceptionHandler<br/>ProblemDetails 400 · 409"]
        svc["TaskService<br/>TimeProvider"]
        domain["TaskItem<br/>regras RN01–RN06"]
        ctx["TaskManagerDbContext<br/>EF Core 10"]
    end

    db[("PostgreSQL 17<br/>tabela tasks")]

    web -- "HTTP JSON" --> ctrl
    dev -. "OpenAPI" .-> ctrl
    ctrl --> svc
    svc --> domain
    svc --> ctx
    ctx -- "Npgsql" --> db
    domain -. "BusinessRuleException<br/>ArgumentException" .-> err
```

Uma requisição entra pelo `TasksController`, que valida o DTO e chama o `TaskService`. O service carrega a tarefa pelo `DbContext`, aplica a regra no `TaskItem` e salva no PostgreSQL. Quando o domínio recusa a operação, o `ApiExceptionHandler` transforma a exceção em `ProblemDetails`. Detalhes em [Arquitetura](docs/arquitetura.md).

## Fluxo de status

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

| Status | Significado | Pode ir para |
|---|---|---|
| `Pending` | Criada, ainda não iniciada | `InProgress`, `Completed`, `Cancelled` |
| `InProgress` | Em andamento | `Completed`, `Cancelled` |
| `Completed` | Concluída; `CompletedAt` é preenchida | nenhum (pode ser arquivada) |
| `Cancelled` | Cancelada | nenhum |

Arquivar não é um status: é a flag `IsArchived`, permitida só em tarefas concluídas. Enquanto arquivada, a tarefa não muda de status nem de dados até ser desarquivada. A troca de status usa `PATCH /api/tasks/{id}/status`; qualquer transição fora da tabela, inclusive para o mesmo status, responde `409 Conflict`.

## Como executar

Pré-requisitos: .NET SDK 10 e Docker Compose.

```bash
cp .env.example .env          # defina POSTGRES_PASSWORD
docker compose up -d db
dotnet restore
ConnectionStrings__DefaultConnection='Host=localhost;Port=5433;Database=task_manager_db;Username=task_manager;Password=sua_senha_local' \
  dotnet run --project src/TaskManager.Api
```

> O ASP.NET Core não lê o `.env`, por isso a connection string vai no ambiente. Em desenvolvimento, o contrato OpenAPI fica em `/openapi/v1.json` e a referência interativa do [Scalar](https://scalar.com) em `/scalar`, onde dá para testar as rotas pelo navegador. Os endpoints estão em [Arquitetura](docs/arquitetura.md#contrato-http) e há exemplos em `src/TaskManager.Api/TaskManager.Api.http`.

## Estrutura

| Caminho | O que tem |
| --- | --- |
| `src/TaskManager.Api` | Aplicação ASP.NET Core: controllers, service, DTOs, modelos, `DbContext` e configurações EF Core |
| `tests/TaskManager.UnitTests` | Testes unitários das regras de domínio |
| `tests/TaskManager.IntegrationTests` | Testes de persistência contra PostgreSQL |
| `docs/` | Documentação técnica |

## Documentação

| Página | O que tem |
| --- | --- |
| [Arquitetura](docs/arquitetura.md) | Camadas, responsabilidades e decisões do MVP |
| [Workflow .NET](docs/workflow-dotnet.md) | Execução local, migrations, testes e ciclo de mudança |
| [Casos de teste](docs/casos-de-teste.md) | Casos do MVP e os testes xUnit que os cobrem |
| [CI e releases](docs/ci-releases.md) | Pipelines, release manual e branch protection |
| [Changelog](CHANGELOG.md) | Histórico de versões |

## Referências

- [ASP.NET Core — Documentação](https://learn.microsoft.com/aspnet/core/)
- [Entity Framework Core — Documentação](https://learn.microsoft.com/ef/core/)
- [Npgsql EF Core Provider](https://www.npgsql.org/efcore/)
- [PostgreSQL 17 — Documentação](https://www.postgresql.org/docs/17/)
- [Design do Task Manager](https://github.com/aqu1no1/designs/tree/main/task-manager)
