# CI e releases

## CI

O workflow `.github/workflows/ci.yml` roda em Pull Requests para `main`, em pushes para `main` e quando é chamado pelo workflow de release. Ele valida formatação e build, depois executa testes unitários e testes de integração com PostgreSQL 17 efêmero. Cada suíte envia seu resultado TRX e cobertura Cobertura como artefatos do workflow. Um script valida que o TRX contém pelo menos um teste descoberto, para impedir que uma suíte vazia apareça como sucesso.

Os testes de integração usam exclusivamente o banco `task_manager_test` criado pelo job; não usam o banco local nem credenciais de produção. Eles sobem a API em memória com `WebApplicationFactory<Program>` (`tests/TaskManager.IntegrationTests/Infrastructure`), que lê a mesma `ConnectionStrings__DefaultConnection`, e fazem as requisições HTTP de verdade contra o PostgreSQL. Todas as classes ficam na coleção `PostgreSQL`, então compartilham uma instância da API e rodam em sequência. Até a primeira migration ser criada, o fixture prepara o schema com `EnsureCreated` a partir do modelo EF Core. Depois que migrations forem adicionadas, ele deverá passar a aplicá-las.

## Release manual

O workflow `.github/workflows/release.yml` aceita somente `workflow_dispatch` na branch `main` e exige uma versão `vMAJOR.MINOR.PATCH`. Antes de publicar, valida a versão do `.csproj`, a seção correspondente do `CHANGELOG.md`, a ausência da tag/release e se o commit ainda é o HEAD de `main`. Depois executa a CI reutilizável e `dotnet publish`.

O workflow não pode publicar enquanto a versão existir somente em `[Unreleased]`. Antes de uma release, atualize `<Version>` no `.csproj` e adicione ao changelog uma seção datada para essa mesma versão.

### CHANGELOG

O `CHANGELOG.md` segue o [Keep a Changelog 1.1.0](https://keepachangelog.com/pt-BR/1.1.0/):

- Cada PR com mudança relevante para quem usa a API adiciona uma linha em `## [Unreleased]`, no grupo certo: `Added`, `Changed`, `Deprecated`, `Removed`, `Fixed` ou `Security`. Só esses seis grupos; grupos vazios não ficam no arquivo.
- As linhas descrevem o efeito para quem consome a API, não o commit. Mudanças só internas (refatoração, testes, CI) ficam fora, a menos que mudem o comportamento.
- Na release, `[Unreleased]` vira `## [X.Y.Z] - AAAA-MM-DD`, um `## [Unreleased]` vazio volta para o topo e os links de comparação no fim do arquivo são atualizados (`[unreleased]` passa a comparar a partir da nova tag e entra a linha da nova versão).
- A versão segue o SemVer: `PATCH` para correções, `MINOR` para funcionalidades compatíveis e `MAJOR` para mudanças que quebram o contrato. Enquanto a API estiver em `0.y.z`, mudanças incompatíveis sobem o `MINOR`.

As notas da GitHub Release são o conteúdo da seção da versão, sem os links do fim do arquivo.

Somente após as verificações e a geração do ZIP a action cria e envia a tag anotada e cria a GitHub Release com as notas da versão. A release não faz deploy nem aplica migrations em produção.

Se a tag for enviada e a criação da GitHub Release falhar, interrompa e investigue antes de tentar novamente. O processo não deve mover a tag para outro commit.

## Configuração no GitHub

Depois de confirmar que os workflows estão passando em Pull Requests, habilite proteção para `main` e exija os checks `Quality and build`, `Unit tests` e `Integration tests (PostgreSQL)`. Os nomes precisam corresponder aos jobs da CI.

Os workflows de CI têm permissão `contents: read`. Somente o job final de publicação recebe `contents: write`. Não são necessários secrets de produção; o PostgreSQL de integração usa credenciais descartáveis do serviço efêmero.

## Desenvolvimento local

`dotnet test` executa ambas as suítes pela solução. Os testes unitários não precisam de serviços externos. Os testes de integração precisam de um PostgreSQL de teste dedicado e da variável `ConnectionStrings__DefaultConnection`; não os execute contra um banco com dados importantes.
