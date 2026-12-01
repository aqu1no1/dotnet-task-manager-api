# Changelog

Todas as mudanças relevantes deste projeto serão documentadas neste arquivo.

O formato é baseado no [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/), e este projeto adere ao [Versionamento Semântico](https://semver.org/lang/pt-BR/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-12-01

Primeira versão da API de tarefas. Ainda não há migrations (o schema é criado a partir do modelo EF Core) nem reabertura de tarefa concluída.

### Added

- Endpoints de tarefas em `/api/tasks`: listar, consultar, criar, editar, mudar status, arquivar, desarquivar e excluir.
- Listagem paginada (`page`, `pageSize` até 100) que devolve `{ items, page, pageSize, totalCount, totalPages }`, com busca no título e na descrição, filtros por status, prioridade, atrasadas e arquivadas (`archived=true` lista só as arquivadas), e ordenação por criação, prazo ou conclusão.
- `GET /api/tasks/summary` com as contagens por status, atrasadas e arquivadas.
- Fluxo de status: `Pending` vai para `InProgress`, `Completed` ou `Cancelled`; `InProgress` vai para `Completed` ou `Cancelled`; `Completed` e `Cancelled` são finais. Pedir o mesmo status é rejeitado.
- `CompletedAt` preenchida ao concluir e cálculo de tarefa atrasada (`IsOverdue`).
- Arquivamento só de tarefas concluídas; uma tarefa arquivada não muda de status, não é editada nem excluída até ser desarquivada.
- Título com `Trim()` e entre 3 e 100 caracteres, descrição de até 2.000 caracteres e prioridade `Low`, `Medium` ou `High`.
- Erros em `ProblemDetails`: `400` para dado inválido, `404` para tarefa inexistente e `409` para regra de negócio.
- Enums `status` e `priority` em texto no JSON; valores numéricos são rejeitados.
- Contrato OpenAPI em `/openapi/v1.json` e referência interativa com Scalar em `/scalar`, só em desenvolvimento.
- Testes unitários do domínio e do service, e testes de integração por HTTP contra PostgreSQL 17, cobrindo os casos CT-01 a CT-50.
- CI com formatação, build, testes unitários e de integração, e release manual pelo GitHub Actions.
- README em português e inglês e documentação de arquitetura, workflow, casos de teste e CI.

[unreleased]: https://github.com/aqu1no1/dotnet-task-manager-api/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/aqu1no1/dotnet-task-manager-api/releases/tag/v0.1.0
