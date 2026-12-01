<div align="center">
  <img src="docs/assets/task-manager-icon-animated.svg" width="110" alt="Task Manager" />

  # Task Manager — API

  🇧🇷 **Português** · 🇺🇸 [English](README.en.md)

  API REST para criar, acompanhar e arquivar tarefas com prioridade, prazo e status.

  [![CI](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml/badge.svg)](https://github.com/aqu1no1/dotnet-task-manager-api/actions/workflows/ci.yml)
</div>

## Sobre

Backend do Task Manager, consumido pelo [front-end em Angular](https://github.com/aqu1no1/angular-task-manager-web). Cada tarefa tem título, descrição, prioridade (`Low`, `Medium`, `High`) e prazo opcional; ela começa pendente e termina concluída ou cancelada. As concluídas podem ser arquivadas, e uma tarefa que passa do prazo sem terminar aparece como atrasada.

**Tecnologias:** `C#` · `ASP.NET Core 10` · `Entity Framework Core 10` · `PostgreSQL 17` · `xUnit` · `Docker Compose` · `OpenAPI` · `Scalar`

## Arquitetura

```mermaid
flowchart LR
    Web["Front-end Angular"] -- "HTTP JSON" --> Controller["TasksController<br/>/api/tasks"]
    Dev["Desenvolvedor"] -. "Scalar em /scalar" .-> Controller

    subgraph API["TaskManager.Api · ASP.NET Core 10"]
        Controller --> Service["TaskService"]
        Service --> Domain["TaskItem<br/>regras RN01–RN06"]
        Service --> Context["TaskManagerDbContext<br/>EF Core"]
        Domain -. "exceção de regra" .-> Errors["ApiExceptionHandler<br/>ProblemDetails"]
    end

    Context -- "Npgsql" --> DB[("PostgreSQL 17")]
```

```mermaid
sequenceDiagram
    participant Cliente as Front-end
    participant API as TasksController
    participant Servico as TaskService
    participant Dominio as TaskItem
    participant Banco as PostgreSQL
    Cliente->>API: PATCH /api/tasks/{id}/status
    API->>Servico: ChangeStatusAsync(id, status)
    Servico->>Banco: Busca a tarefa
    Banco-->>Servico: Tarefa ou nada
    alt tarefa não existe
        API-->>Cliente: 404 Not Found
    else transição permitida
        Servico->>Dominio: TransitionTo(status)
        Servico->>Banco: SaveChanges
        API-->>Cliente: 200 OK com a tarefa
    else transição proibida
        Dominio-->>API: BusinessRuleException
        API-->>Cliente: 409 Conflict (ProblemDetails)
    end
```

O controller valida o DTO e chama o service, que aplica a regra no `TaskItem` e salva pelo EF Core. Detalhes das camadas e decisões em [Arquitetura](docs/arquitetura.md).

### Fluxo de status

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

Arquivar não é um status: é a flag `IsArchived`, permitida só em tarefas concluídas, e uma tarefa arquivada não muda até ser desarquivada. Qualquer transição fora do diagrama, inclusive para o mesmo status, responde `409 Conflict`.

## Endpoints

| Método | Rota | O que faz |
| --- | --- | --- |
| `GET` | `/api/tasks` | Lista as tarefas com paginação, busca, filtros (status, prioridade, atrasadas, arquivadas) e ordenação |
| `GET` | `/api/tasks/summary` | Contagens por status, atrasadas e arquivadas |
| `GET` | `/api/tasks/{id}` | Consulta uma tarefa |
| `POST` | `/api/tasks` | Cria uma tarefa |
| `PUT` | `/api/tasks/{id}` | Edita título, descrição, prioridade e prazo |
| `PATCH` | `/api/tasks/{id}/status` | Muda o status |
| `POST` | `/api/tasks/{id}/archive` | Arquiva uma tarefa concluída |
| `POST` | `/api/tasks/{id}/unarchive` | Desarquiva uma tarefa |
| `DELETE` | `/api/tasks/{id}` | Exclui uma tarefa que não está arquivada |

> Erros usam `ProblemDetails`: `400` para dado inválido, `404` para tarefa inexistente e `409` para regra de negócio. Em desenvolvimento, o contrato OpenAPI fica em `/openapi/v1.json` e a referência interativa do [Scalar](https://scalar.com) em `/scalar`. Há exemplos de requisição em `src/TaskManager.Api/TaskManager.Api.http`.

## Como executar

```bash
cp .env.example .env          # defina POSTGRES_PASSWORD
docker compose up -d db
dotnet restore
ConnectionStrings__DefaultConnection='Host=localhost;Port=5433;Database=task_manager_db;Username=task_manager;Password=sua_senha_local' \
  dotnet run --project src/TaskManager.Api
```

> Pré-requisitos: .NET SDK 10 e Docker Compose. O ASP.NET Core não lê o `.env`, por isso a connection string vai no ambiente. Os atalhos do `Makefile` estão em [Workflow .NET](docs/workflow-dotnet.md).

## Documentação

| Página | O que tem |
| --- | --- |
| [Arquitetura](docs/arquitetura.md) | Camadas, regras de negócio, decisões do MVP e contrato HTTP |
| [Workflow .NET](docs/workflow-dotnet.md) | Execução local, `make`, migrations e ciclo de mudança |
| [Casos de teste](docs/casos-de-teste.md) | Casos CT-01 a CT-38 e os testes xUnit que os cobrem |
| [CI e releases](docs/ci-releases.md) | Pipelines, testes na CI, release manual e branch protection |
| [Changelog](CHANGELOG.md) | Histórico de versões |

## Referências

- [ASP.NET Core — Documentação](https://learn.microsoft.com/aspnet/core/)
- [Entity Framework Core — Documentação](https://learn.microsoft.com/ef/core/)
- [Npgsql EF Core Provider](https://www.npgsql.org/efcore/)
- [PostgreSQL 17 — Documentação](https://www.postgresql.org/docs/17/)
- [Scalar — ASP.NET Core](https://scalar.com/products/api-references/integrations/aspnetcore/integration)
- [Mermaid — Diagramas](https://mermaid.js.org/intro/)
- [Design do Task Manager](https://github.com/aqu1no1/designs/tree/main/task-manager)
