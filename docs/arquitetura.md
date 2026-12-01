# Arquitetura da API

O fluxo principal será `Controller → Service → DbContext → PostgreSQL`.

- Controllers cuidam das rotas HTTP, dos DTOs e dos códigos de resposta.
- Services aplicam regras de negócio e coordenam operações.
- `TaskManagerDbContext` e configurações EF Core cuidam do acesso e mapeamento do banco.
- DTOs definem o contrato HTTP; entidades do EF Core não são expostas diretamente.

Manter a solução simples no MVP: sem repository genérico, MediatR ou CQRS.

## Regras de negócio do MVP

As regras ficam no `TaskItem`. Uma violação lança `BusinessRuleException` (`Common/Errors`); dado inválido, como título fora do limite, lança `ArgumentException`.

| Estado atual | Próximos estados permitidos |
|---|---|
| `Pending` | `InProgress`, `Completed`, `Cancelled` |
| `InProgress` | `Completed`, `Cancelled` |
| `Completed` | nenhum |
| `Cancelled` | nenhum |

- O título passa por `Trim()` antes da validação e precisa ter entre 3 e 100 caracteres.
- Concluir preenche `CompletedAt`; iniciar e cancelar mantêm `CompletedAt` nulo.
- Somente tarefas concluídas podem ser arquivadas. Uma tarefa arquivada não muda de status nem de dados até ser desarquivada.

Decisões tomadas para o MVP:

- Pedir o mesmo status (por exemplo `Completed → Completed`) é rejeitado, como qualquer transição fora da tabela.
- Uma tarefa concluída não é reaberta.
- Um prazo (`DueDate`) no passado é aceito; a tarefa aparece como atrasada.
- Uma tarefa pode ser excluída (`DELETE`, remoção física do banco) em qualquer status, menos quando está arquivada: tarefas arquivadas são somente leitura até serem desarquivadas.

## Service

`TaskService` carrega a tarefa pelo `TaskManagerDbContext`, chama o método de domínio e salva. Ele devolve `TaskResponseDto`, ou `null` quando a tarefa não existe, e deixa as exceções de regra (`BusinessRuleException`) e de dado inválido (`ArgumentException`) subirem para a API.

O relógio vem de um `TimeProvider` injetado (`TimeProvider.System` na API). Os testes do service usam um relógio fixo e o provedor InMemory do EF Core, então `CreatedAt`, `CompletedAt` e `IsOverdue` são verificados com valores exatos, sem depender de `DateTimeOffset.UtcNow`.

## Contrato HTTP

| Método e rota | Corpo | Sucesso | Erros |
|---|---|---|---|
| `GET /api/tasks` | — | `200` com uma página | `400` |
| `GET /api/tasks/summary` | — | `200` com as contagens | — |
| `GET /api/tasks/{id}` | — | `200` | `404` |
| `POST /api/tasks` | `CreateTaskDto` | `201` com `Location` | `400` |
| `PUT /api/tasks/{id}` | `UpdateTaskDto` | `200` | `400`, `404`, `409` |
| `PATCH /api/tasks/{id}/status` | `ChangeTaskStatusDto` | `200` | `400`, `404`, `409` |
| `POST /api/tasks/{id}/archive` | — | `200` | `404`, `409` |
| `POST /api/tasks/{id}/unarchive` | — | `200` | `404`, `409` |
| `DELETE /api/tasks/{id}` | — | `204` | `404`, `409` |

### Listagem

`GET /api/tasks` aceita estes parâmetros de query, todos opcionais:

| Parâmetro | Padrão | O que faz |
|---|---|---|
| `page` | `1` | Página, a partir de 1 |
| `pageSize` | `20` | Itens por página, de 1 a 100 |
| `status` | — | `Pending`, `InProgress`, `Completed` ou `Cancelled` |
| `priority` | — | `Low`, `Medium` ou `High` |
| `search` | — | Texto no título ou na descrição, sem diferenciar maiúsculas (até 100 caracteres) |
| `overdue` | `false` | Só tarefas abertas com prazo vencido |
| `archived` | `false` | `false` lista as ativas; `true`, só as arquivadas |
| `sort` | `Newest` | `Newest` (criação, mais nova primeiro), `DueDate` (prazo mais próximo primeiro, sem prazo por último) ou `CompletedAt` (conclusão mais recente primeiro) |

A resposta é `{ items, page, pageSize, totalCount, totalPages }`. Valores fora dos limites ou desconhecidos respondem `400`.

`GET /api/tasks/summary` devolve `{ total, pending, inProgress, completed, cancelled, overdue, archived }`. As contagens por status e `overdue` consideram só as tarefas ativas; `archived` conta as arquivadas. É o que alimenta os contadores da Home, das abas e da barra lateral do design.

- Enums (`status`, `priority`) trafegam como texto, por exemplo `"InProgress"`. Números são rejeitados com `400`.
- Todo erro usa `ProblemDetails` (`application/problem+json`):
  - `400`: DTO inválido (`ValidationProblemDetails`, com `errors` por campo) ou dado recusado pelo domínio, como um título que fica com menos de 3 caracteres depois do `Trim()`.
  - `404`: tarefa inexistente.
  - `409`: violação de regra de negócio (`BusinessRuleException`), como concluir uma tarefa cancelada, editar uma arquivada ou excluir uma arquivada.
- O mapeamento das exceções fica em `Common/Errors/ApiExceptionHandler.cs`. Exceções não previstas seguem como `500`.
