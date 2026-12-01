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
- Não há exclusão de tarefas: arquivar é a forma de tirá-las da lista.
