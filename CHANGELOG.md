# Changelog

Todas as alterações relevantes deste projeto serão documentadas aqui.

O formato segue Keep a Changelog e o versionamento segue Semantic Versioning.

## [Unreleased]

### Added
- Estrutura inicial da API, projetos de teste e documentação de CI/CD.
- Endpoints de tarefas em `/api/tasks`: listar, consultar, criar, editar, mudar status, arquivar e desarquivar.
- Erros em `ProblemDetails`: `400` para dado inválido, `404` para tarefa inexistente e `409` para regra de negócio.
- Enums `status` e `priority` em texto no JSON.
- Referência interativa da API com Scalar em `/scalar`, só em desenvolvimento.
- `DELETE /api/tasks/{id}` exclui uma tarefa; tarefas arquivadas não podem ser excluídas.
- Listagem `GET /api/tasks` paginada, com busca, filtros por status, prioridade, atrasadas e arquivadas, e ordenação por criação, prazo ou conclusão.
- `GET /api/tasks/summary` com as contagens por status, atrasadas e arquivadas.

### Changed
- Uma tarefa pendente pode ser concluída diretamente, sem passar por em andamento.
- Pedir o mesmo status da tarefa é rejeitado.
- Uma tarefa arquivada não muda de status, não é editada e não é arquivada de novo; só pode ser desarquivada.
- Violações de regra de negócio passam a usar `BusinessRuleException`.
