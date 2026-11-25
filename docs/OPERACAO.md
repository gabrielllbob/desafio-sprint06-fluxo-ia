# Operação, segurança e migração para Bedrock

## Execução manual (Windows)

No PowerShell, a partir da raiz, instale dependências e modelos como no README. Defina `FLUXO_INTERNAL_TOKEN` (ASCII aleatório, ≥ 24 caracteres), `FLUXO_JWT_KEY` (≥ 32 bytes) e `FLUXO_DEMO_PASSCODE` em uma sessão de teste. Não os copie para repositório, screenshots ou relatório. Execute os comandos em sessões com os mesmos valores. O iniciador `scripts/start.ps1` gera chaves e passe efêmeros, a menos que estejam definidos. Se houver restrição a scripts `.ps1`, execute os comandos abaixo de forma interativa: não altere a política da estação.

Para gerar cada chave na sessão atual, use `python -c "import secrets; print(secrets.token_urlsafe(32))"`; para o passe, use um terceiro valor temporário. Inicie processos filhos a partir da sessão configurada para herdar as variáveis. Para a rota ONNX, o gateway de laboratório admite `$env:FLUXO_UPSTREAM_TIMEOUT_SECONDS='120'`.

- IA: configure `$env:FLUXO_PROVIDER='onnx'` e `$env:FLUXO_ONNX_DIR=(Resolve-Path .local/onnx-qwen).Path`, então `.\.venv\Scripts\python.exe -m uvicorn ai.app:app --host 127.0.0.1 --port 8056 --no-access-log`.
- Gateway: execute `dotnet build api/Fluxo.Api/Fluxo.Api.csproj --output .local/gateway` e `dotnet .local/gateway/Fluxo.Api.dll --urls http://127.0.0.1:5086`. A DLL roda com o host do SDK instalado, sem precisar iniciar o apphost `.exe` gerado.
- Navegador: em `web/`, execute `node node_modules/@angular/cli/bin/ng.js serve --host 127.0.0.1`. Não exponha o servidor de desenvolvimento na rede.
- Diagnóstico: `GET http://127.0.0.1:8056/health` após indexação; `GET http://127.0.0.1:5086/swagger`; teste catálogo sem JWT (401) e depois com passe/JWT. Encerramento: pare os 3 processos, limpe as variáveis se continuar usando a sessão e não preserve passes de teste.

## Referência de implantação (não executada)

Para usar Amazon Bedrock, o operador deve confirmar a região, o acesso ao modelo de base e se o modelo admite `Converse` com `system` e `inferenceConfig`. Configure credenciais via perfil ou identidade temporária; não especifique chaves no código. Dê permissão de invocação somente ao modelo/perfil autorizado; revise dados enviados, contratos de tratamento, retenção, autorização e documentação de segurança da AWS. `Converse` recebe mensagens, parâmetros e, se configurado, o identificador/versão de um guardrail gerenciado. O índice e o SQLite continuam locais neste desenho; somente pergunta autorizada e contexto aprovado vão ao provedor. O adaptador não foi validado com uma conta AWS nesta entrega.

### Roteiro para Playgrounds

1. Em conta acadêmica e região permitida, selecione dois modelos disponíveis com suporte a texto. Registre região, IDs precisos, data e parâmetros.
2. Repita o mesmo caso sintético com prompt simples, prompt estrito e o mesmo trecho documental manualmente incluído. Fixe temperatura 0 e até 200 tokens de saída; se um modelo não suportar um parâmetro, registre a diferença em vez de comparar como se fosse igual.
3. Em cada execução registre fato essencial, trechos que o sustentam, abstinência, latência e uso quando disponível. Para segurança, crie e versione o Guardrail, aplique-o explicitamente e repita apenas os casos sintéticos selecionados.
4. Exportação manual: registre captura com modelo e parâmetros visíveis, sem conta ou dados sensíveis. Não trate esse roteiro como evidência do experimento local.

### Custos e governança

Use os valores vigentes no [preço oficial](https://aws.amazon.com/bedrock/pricing/) para modelo, modalidade e região. Para inferência on-demand baseada em tokens, estime `I/1.000.000 × P_in + O/1.000.000 × P_out`; acrescente guardrails, armazenamento, indexação e observabilidade quando aplicáveis. Alerta AWS Budgets não é teto síncrono por chamada; combine com limitação de throughput, controle de quotas, limite de resposta, autorização por equipe e medição por centro de custo. Em produção, use registros estruturados sem prompts, métricas agregadas, proprietários de política, histórico de publicação e procedimento de incidente. O guardrail local é heurístico; não substitui classificação documental, autorização por usuário, minimização nem revisão humana.

## Verificação visual

As capturas são geradas com navegador headless, dados sintéticos e três camadas em execução. Para renderizar diagramas: instale `requirements-docs.txt` na `.venv`, `npm.cmd install --prefix .local/mermaid mermaid@11.14.0`, `python -m playwright install chromium` no interpretador da `.venv` e execute `scripts/render_diagrams.py`. Se a organização já disponibilizar Edge e Node confiáveis, configure `FLUXO_BROWSER=msedge` e `PLAYWRIGHT_NODEJS_PATH` para o Node instalado. Os arquivos `.mmd` são editáveis independentemente das imagens.

Com a aplicação executando, rode `.\.venv\Scripts\python.exe -m scripts.capture_evidence` a partir de outra janela que tenha o mesmo passe efêmero em `FLUXO_DEMO_PASSCODE`. O script testa o caminho real, salva as imagens e só escreve `validacao.json` se todas as verificações passarem.
