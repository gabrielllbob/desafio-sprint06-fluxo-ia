# Fluxo IA — web (Angular 22)

Estação de trabalho: acesso por passe local, chat com fontes/rastro e catálogo filtrável.

```bash
node "C:/Program Files/nodejs/node_modules/npm/bin/npm-cli.js" install
node node_modules/@angular/cli/bin/ng.js serve   # http://127.0.0.1:4200, proxy /api -> http://localhost:5086
node node_modules/@angular/cli/bin/ng.js build   # dist/fluxo-ia-web
node node_modules/@angular/cli/bin/ng.js test --watch=false
```

- JWT apenas em memória (signal em `AuthStore`); interceptor anexa `Authorization` só em `/api/*` (exceto `/api/session/*`) e encerra a sessão em 401.
- Nenhum passe/credencial no código: o usuário digita o passe exibido na inicialização da API.
- Seletores estáveis (`data-testid`): `access-form`, `workbench`, `chat`, `suggestion`, `chat-input`, `chat-submit`,
  `chat-loading`, `chat-error`, `chat-response` (+`data-status`), `chat-sources`, `chat-trace`, `catalog`,
  `catalog-filter`, `catalog-search`, `catalog-area` (+`data-area`), `catalog-count`, `catalog-empty`, `doc-card`
  (+`data-doc-id`), `doc-open`, `doc-dialog`, `doc-dialog-close`, `session-status`, `logout`, `live-region`.
