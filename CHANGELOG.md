# Changelog

Todas as alterações relevantes deste projeto serão documentadas aqui.

O formato segue Keep a Changelog e o versionamento segue Semantic Versioning.

## [Unreleased]

### Added
- Estrutura inicial da API, projetos de teste e documentação de CI/CD.

### Changed
- Uma tarefa pendente pode ser concluída diretamente, sem passar por em andamento.
- Pedir o mesmo status da tarefa é rejeitado.
- Uma tarefa arquivada não muda de status, não é editada e não é arquivada de novo; só pode ser desarquivada.
- Violações de regra de negócio passam a usar `BusinessRuleException`.
