# Casos de teste

Mapeamento entre os casos de teste do MVP e os testes xUnit que os verificam. As regras e as decisões estão em [Arquitetura](arquitetura.md#regras-de-negócio-do-mvp) e o contrato HTTP em [Contrato HTTP](arquitetura.md#contrato-http).

Um caso só conta como pronto quando o teste roda na CI e verifica o comportamento real da aplicação.

## Regras de negócio

| Código | Regra |
|---|---|
| RN01 | O título deve conter entre 3 e 100 caracteres, depois do `Trim()`. |
| RN02 | Uma tarefa cancelada não pode ser concluída. |
| RN03 | Uma tarefa concluída não pode ser cancelada. |
| RN04 | Ao concluir uma tarefa, `CompletedAt` é preenchida automaticamente. |
| RN05 | Somente tarefas concluídas podem ser arquivadas. |
| RN06 | Uma tarefa arquivada não pode ser alterada, exceto para desarquivamento. |

## Onde ficam os testes

| Projeto | Pasta | O que cobre |
|---|---|---|
| `TaskManager.UnitTests` | `Models/` | Regras do `TaskItem`, sem banco e sem HTTP |
| `TaskManager.UnitTests` | `Services/` | `TaskService` com EF Core InMemory e relógio fixo |
| `TaskManager.IntegrationTests` | `Controllers/` | Requisições HTTP contra a API em memória e o PostgreSQL de teste |
| `TaskManager.IntegrationTests` | `Persistence/` | Leitura e gravação direta pelo `DbContext` |

Os nomes seguem `Metodo_Cenario_ResultadoEsperado`. Nas tabelas abaixo, `Models/`, `Services/` e `Controllers/` indicam o projeto acima.

## Cadastro de tarefas (RN01)

| ID | Cenário | Teste |
|---|---|---|
| CT-01 | Criar tarefa válida | `Controllers/TaskCreationTests.Create_WithValidTitle_ShouldReturnCreatedPendingTask` |
| CT-02 | Título curto (`AB`) | `Models/TaskItemTitleTests.Create_WithInvalidTitle_ShouldFail`, `Controllers/TaskCreationTests.Create_WithInvalidTitle_ShouldReturnValidationProblem` |
| CT-03 | Título com 3 caracteres | `Models/TaskItemTitleTests.Create_WithTitleAtLengthLimit_ShouldSucceed`, `Controllers/TaskCreationTests.Create_WithTitleAtLengthLimit_ShouldSucceed` |
| CT-04 | Título com 100 caracteres | os mesmos de CT-03 |
| CT-05 | Título com 101 caracteres | os mesmos de CT-02 |
| CT-06 | Título vazio | os mesmos de CT-02 |
| CT-07 | JSON sem `title` | `Models/TaskItemTitleTests.Create_WithoutTitle_ShouldFail`, `Controllers/TaskCreationTests.Create_WithoutTitle_ShouldReturnValidationProblem` |
| CT-08 | Apenas espaços | os mesmos de CT-02; `Controllers/TaskCreationTests.Create_WithTitleShorterThanThreeCharactersAfterTrim_ShouldReturnBadRequest` cobre `"  AB  "` |

## Alteração de status (RN02 e RN03)

| ID | Cenário | Teste |
|---|---|---|
| CT-09 | `Pending → InProgress` | `Models/TaskItemStatusTests.TransitionTo_WhenTaskIsPending_ShouldAllowNextStatus` |
| CT-10 | `Pending → Completed` | o mesmo de CT-09 |
| CT-11 | `InProgress → Completed` | `Models/TaskItemStatusTests.TransitionTo_WhenTaskIsInProgress_ShouldAllowNextStatus` |
| CT-12 | `Pending → Cancelled` | o mesmo de CT-09 |
| CT-13 | `InProgress → Cancelled` | o mesmo de CT-11 |
| CT-14 | Concluir cancelada | `Models/TaskItemStatusTests.Complete_WhenTaskIsCancelled_ShouldFail`, `Controllers/TaskStatusTests.ChangeStatus_WhenTaskIsCancelled_ShouldNotComplete` |
| CT-15 | Cancelar concluída | `Models/TaskItemStatusTests.Cancel_WhenTaskIsCompleted_ShouldFail` |
| CT-16 | `InProgress → Pending` | `Models/TaskItemStatusTests.TransitionTo_WhenTransitionIsNotInTheMvpFlow_ShouldFailAndKeepTask` |
| CT-17 | `Completed → InProgress` | o mesmo de CT-16 |
| CT-18 | `Cancelled → InProgress` | o mesmo de CT-16 |
| — | Mesmo status | `Models/TaskItemStatusTests.TransitionTo_WhenStatusIsTheSame_ShouldFail` |

## Data de conclusão (RN04)

| ID | Cenário | Teste |
|---|---|---|
| CT-19 | Nova tarefa sem `CompletedAt` | `Controllers/TaskCreationTests.Create_WithValidTitle_ShouldPersistTaskWithoutCompletedAt` |
| CT-20 | Iniciar mantém `CompletedAt` nulo | `Models/TaskItemStatusTests.Start_WhenTaskIsPending_ShouldKeepCompletedAtNull`, `Controllers/TaskStatusTests.ChangeStatus_ToInProgress_ShouldKeepCompletedAtNull` |
| CT-21 | Concluir preenche `CompletedAt` | `Models/TaskItemStatusTests.Complete_WhenTaskIsOpen_ShouldSetCompletedAt`, `Services/TaskServiceTests.ChangeStatusAsync_ToCompleted_ShouldSetCompletedAtFromClock` |
| CT-22 | `CompletedAt` persistida | `Controllers/TaskStatusTests.ChangeStatus_ToCompleted_ShouldPersistCompletedAt` |
| CT-23 | Cancelar mantém `CompletedAt` nulo | `Models/TaskItemStatusTests.Cancel_WhenTaskIsOpen_ShouldKeepCompletedAtNull` |

Os testes de domínio e de service recebem o instante (`occurredAt` ou um `TimeProvider` fixo) e comparam valores exatos. O teste HTTP usa o relógio real e confere um intervalo, com 1 ms de folga porque o PostgreSQL guarda microssegundos.

## Arquivamento (RN05 e RN06)

| ID | Cenário | Teste |
|---|---|---|
| CT-24 | Arquivar concluída | `Models/TaskItemArchiveTests.Archive_WhenTaskIsCompleted_ShouldSucceed` |
| CT-25 | Arquivar pendente | `Models/TaskItemArchiveTests.Archive_WhenTaskIsNotCompleted_ShouldFail`, `Controllers/TaskArchiveTests.Archive_WhenTaskIsNotCompleted_ShouldReturnConflict` |
| CT-26 | Arquivar em andamento | `Models/TaskItemArchiveTests.Archive_WhenTaskIsNotCompleted_ShouldFail` |
| CT-27 | Arquivar cancelada | o mesmo de CT-26 |
| CT-28 | Editar arquivada | `Models/TaskItemArchiveTests.Update_WhenTaskIsArchived_ShouldFail`, `Controllers/TaskArchiveTests.Update_WhenTaskIsArchived_ShouldReturnConflict` |
| CT-29 | Mudar status de arquivada | `Models/TaskItemArchiveTests.TransitionTo_WhenTaskIsArchived_ShouldFail`, `Controllers/TaskArchiveTests.ChangeStatus_WhenTaskIsArchived_ShouldReturnConflict` |
| CT-30 | Desarquivar | `Models/TaskItemArchiveTests.Unarchive_WhenTaskIsArchived_ShouldSucceed`, `Controllers/TaskArchiveTests.Unarchive_WhenTaskIsArchived_ShouldPersistUnarchivedState` |
| CT-31 | `IsArchived` persistido | `Controllers/TaskArchiveTests.Archive_WhenTaskIsCompleted_ShouldPersistArchivedState` |

## Exclusão

| ID | Cenário | Teste |
|---|---|---|
| CT-39 | Excluir tarefa não arquivada | `Models/TaskItemArchiveTests.EnsureCanBeDeleted_WhenTaskIsNotArchived_ShouldSucceed`, `Services/TaskServiceTests.DeleteAsync_WhenTaskExists_ShouldRemoveIt`, `Controllers/TaskDeleteTests.Delete_WhenTaskIsNotArchived_ShouldRemoveIt` |
| CT-40 | Excluir arquivada | `Models/TaskItemArchiveTests.EnsureCanBeDeleted_WhenTaskIsArchived_ShouldFail`, `Services/TaskServiceTests.DeleteAsync_WhenTaskIsArchived_ShouldFailAndKeepIt`, `Controllers/TaskDeleteTests.Delete_WhenTaskIsArchived_ShouldReturnConflictAndKeepIt` |
| CT-41 | Excluir inexistente | `Services/TaskServiceTests.DeleteAsync_WhenTaskDoesNotExist_ShouldReturnFalse`, `Controllers/TaskDeleteTests.Delete_WhenTaskDoesNotExist_ShouldReturnNotFound` |

## Listagem e resumo

| ID | Cenário | Teste |
|---|---|---|
| CT-42 | Lista padrão só com ativas, mais nova primeiro | `Services/TaskServiceListTests.ListAsync_ByDefault_ShouldReturnOnlyActiveTasksNewestFirst`, `Controllers/TaskArchiveTests.List_ShouldSeparateActiveAndArchivedTasks` |
| CT-43 | `archived=true` só com arquivadas | `Services/TaskServiceListTests.ListAsync_WithArchived_ShouldReturnOnlyArchivedTasks`, o mesmo teste de controller de CT-42 |
| CT-44 | Paginação e totais | `Services/TaskServiceListTests.ListAsync_WithPage_ShouldReturnThatPageAndTotals`, `Controllers/TaskListTests.List_WithPageAndSearch_ShouldReturnPageAndTotals` |
| CT-45 | Filtros de status e prioridade combinados | `Services/TaskServiceListTests.ListAsync_WithStatusAndPriority_ShouldCombineFilters`, `Controllers/TaskListTests.List_WithStatusAndPriority_ShouldCombineFilters` |
| CT-46 | Busca no título e na descrição sem diferenciar maiúsculas | `Services/TaskServiceListTests.ListAsync_WithSearch_ShouldMatchTitleOrDescriptionIgnoringCase`, `Controllers/TaskListTests.List_WithSearch_ShouldIgnoreCase` |
| CT-47 | Somente atrasadas | `Services/TaskServiceListTests.ListAsync_WithOverdue_ShouldReturnOnlyOpenTasksPastDueDate`, `Controllers/TaskListTests.List_WithOverdue_ShouldReturnOnlyOpenTasksPastDueDate` |
| CT-48 | Ordenação por prazo | `Services/TaskServiceListTests.ListAsync_SortedByDueDate_ShouldPutTasksWithoutDueDateLast`, `Controllers/TaskListTests.List_SortedByDueDate_ShouldReturnSoonestFirst` |
| CT-49 | Query inválida | `Controllers/TaskListTests.List_WithInvalidQuery_ShouldReturnBadRequest` |
| CT-50 | Resumo de contagens | `Services/TaskServiceListTests.GetSummaryAsync_ShouldCountActiveTasksByStatusOverdueAndArchived`, `Controllers/TaskListTests.Summary_AfterCreatingTasks_ShouldCountThem` |

## API e persistência

| ID | Requisição | Resultado | Teste |
|---|---|---|---|
| CT-32 | `POST /api/tasks` válido | `201` com `Location` | `Controllers/TaskCreationTests.Create_WithValidTitle_ShouldReturnCreatedPendingTask` |
| CT-33 | `POST /api/tasks` inválido | `400` com `ValidationProblemDetails` | `Controllers/TaskCreationTests.Create_WithInvalidTitle_ShouldReturnValidationProblem`, `Create_WithoutPriority_ShouldReturnValidationProblem` |
| CT-34 | `GET /api/tasks/{id}` existente | `200` com o DTO | `Controllers/TaskQueryTests.GetById_WhenTaskExists_ShouldReturnTask` |
| CT-35 | `GET /api/tasks/{id}` inexistente | `404` | `Controllers/TaskQueryTests.GetById_WhenTaskDoesNotExist_ShouldReturnNotFound` |
| CT-36 | `PATCH /api/tasks/{id}/status` proibido | `409` com `ProblemDetails` | `Controllers/TaskStatusTests.ChangeStatus_WhenTransitionIsNotAllowed_ShouldReturnConflictAndKeepTask` |
| CT-37 | Atualizar e consultar de novo | Dados persistidos | `Controllers/TaskQueryTests.Update_WhenTaskIsOpen_ShouldPersistNewDetails` |
| CT-38 | Arquivar e consultar de novo | Arquivamento persistido | `Controllers/TaskArchiveTests.Archive_WhenTaskIsCompleted_ShouldPersistArchivedState` |

## Fora do MVP

- Reabrir tarefa concluída.
- Testes E2E com o front-end Angular.
