# 1. Problema, objetivo e escopo

A Horizonte Atendimento, prestadora de serviços fictícia, tem procedimentos em documentos de RH, TI, Financeiro e Operações. Em vez de pedir a interpretação da norma em um canal informal, o colaborador consulta um assistente que informa de onde veio a regra e indica quando não encontrou sustentação. O objetivo é demonstrar o ciclo completo de consulta, recuperação, geração e controle de ações, não informatizar toda a empresa.

**Questão de avaliação:** o contexto documental melhora o atendimento de critérios factuais nas perguntas selecionadas? Um filtro de entrada altera o comportamento diante de solicitações sensíveis? A hipótese é que a recuperação aumenta o acerto de regras fictícias nas quais um modelo geral não foi treinado e que as ações limitadas mantêm a consulta a protocolo fora do fluxo generativo.

| Requisito | Critério de aceitação |
|---|---|
| R1 · Consulta normativa | Resposta em português com documento, seção e trecho recuperado |
| R2 · Protocolo | Retornar apenas status, equipe e próximo passo sintético pelo identificador |
| R3 · Checklist | Recomendar passos sustentados pela norma, sem executá-los |
| R4 · Proteção | Rejeitar acesso sem sessão, aplicar limites e não enviar solicitações reconhecidas como sensíveis à geração |
| R5 · Reprodutibilidade | Publicar modelos/versões, instruções, casos, respostas, gráficos e limitações |

**Escopo:** políticas sintéticas curadas, um perfil demonstrativo, uma pergunta por chamada e leitura de registros. Fora de escopo: dados reais, SSO, integrações de negócio com escrita, portal administrativo, implantação produtiva e validação AWS. GitHub distribui código e evidências; a entrega oficial é no AVA.

O sprint articula plataformas de IA generativa, integração de modelos, recuperação de contexto, agentes, segurança e um projeto integrador. Nesta proposta, esses blocos se materializam na comparação de prompts, no índice E5, no agente com ferramentas fixas e nos testes de governança (DESAFIO 06, [s. d.], p. 1–2).

# 2. Arquitetura e fundamentos

@fig diagrams/arquitetura.png | Figura 1 · Arquitetura lógica. A seta tracejada indica alternativa opcional, não utilizada no ensaio local.

Angular apresenta a consulta, o catálogo, as fontes e o rastro. No ASP.NET Core 10, os controllers validam o contrato e delegam a serviços; o repositório mantém as operações SQLite separadas do HTTP. O FastAPI carrega o corpus no início e orquestra o índice e o modelo. Cada camada pode ser testada de forma independente. A separação adiciona latência e pontos de falha, mas mostra explicitamente a fronteira entre cliente, aplicação, recuperação e inferência.

Um **LLM** estima a sequência de tokens condicionada ao contexto. **Tokens** são unidades do tokenizador, não necessariamente palavras; para a geração local, o limite é 200 tokens novos. **Contexto** abrange mensagem de sistema, pergunta e trechos fornecidos; crescer o contexto não corrige fontes irrelevantes. **Embeddings** são vetores para fins de similaridade e não são respostas. Em RAG, há memória não paramétrica (índice atualizado com os documentos) e geração condicionada a essa evidência, sem retreinar o gerador (LEWIS et al., 2020).

No protótipo, o orquestrador Python explícito facilita seguir e testar cada passo. O LangChain oferece abstrações para carregadores, embeddings, bancos vetoriais e retrievers; é uma alternativa de integração, não uma biblioteca usada neste código (LANGCHAIN, [s. d.]). Um fluxo RAG de duas etapas é previsível; o agente acrescenta decisão de rota antes da recuperação.

# 3. Corpus, vetorização e RAG

@corpus

A ingestão lê somente Markdown local aprovado. O cabeçalho define ID, área, versão e resumo; cada título de nível 2 delimita um trecho. O parser valida ID, unicidade e tamanho, conserva metadados e atribui a cada trecho o identificador do documento seguido da sequência. Editar documentos exige reiniciar o processo para reconstruir o índice. Nesta edição não há upload, OCR nem busca em conteúdo externo.

O codificador multilingual-e5-small, exportado em ONNX quantizado INT8, produz vetores densos de 384 dimensões. Texto indexado: título, seção e corpo, com prefixo `passage:`; consulta: prefixo `query:`. Em cada chamada, a representação resulta da média de estados ocultos ponderada pela máscara de atenção e é normalizada pela norma L2 (WANG et al., 2024; INTfloat, [s. d.]).

**Ranking:** cosseno(q, d) = (q · d) / (||q|| × ||d||). Com vetores unitários, basta o produto escalar. A busca é exata, O(N × D) para N trechos e D=384; é adequada ao corpus pequeno. Desempate por ID estabiliza a ordem. O índice reside na memória do processo, e o SQLite guarda apenas os protocolos. Similaridade é ranking, não probabilidade de a resposta estar certa.

**Geração:** para políticas usa-se o primeiro trecho que alcança o limiar {{threshold}}. Sem esse trecho, o sistema se abstém antes de chamar o modelo. O prompt instrui a copiar prazos e nomes, tratar os trechos como dados e sinalizar `SEM BASE` quando faltar informação. O servidor associa a fonte recuperada à resposta; isso não prova que o trecho sustenta cada frase gerada.

**Checklist:** no ensaio inicial, a geração da lista falhou no navegador por timeout, inclusive com limite de 120 s no gateway concorrendo com a avaliação em CPU. O agente passou a transcrever etapas consecutivas do trecho recuperado, em vez de delegar a redação ao modelo. Sem uma sequência válida, devolve ausência de evidência. Assim a lista preserva ordem, responsáveis e datas e não consome tokens de geração.

# 4. Agente e modelo de dados

A decisão de ferramenta usa regras de intenção e validação, não chamadas de função sugeridas livremente pelo modelo. É um agente de fluxo limitado: interpreta a solicitação, escolhe uma capacidade autorizada, coleta contexto e compõe um resultado. Não há memória conversacional persistente; o contexto relevante é reconstruído por turno. O histórico de interface, quando presente, não é dado automaticamente ao gerador.

| Ferramenta | Evidência utilizada | Efeito |
|---|---|---|
| `buscar_politica` | Seção ranqueada pelo índice | Resposta com trecho consultável |
| `consultar_protocolo` | ID HZ-0000, SQL parametrizado | Leitura de status sem tokens de LLM |
| `montar_checklist` | Seção com etapas sequenciais versionadas | Transcrição das etapas; sem geração ou execução |

@fig diagrams/der.png | Figura 2 · DER do registro de protocolos. Documentos e embeddings não pertencem a essa tabela.

@fig diagrams/sequencia.png | Figura 3 · Sequência do chat: recusa antecipada, leitura de protocolo ou recuperação para consulta e checklist.

# 5. Interface, design e evidência visual

A tela é uma estação de consulta. Chat e catálogo ficam lado a lado em desktop e em coluna no celular. O azul-marinho `#132A35` organiza a navegação; o verde-petróleo `#146256` marca a ação; superfícies brancas e um fundo discreto separam blocos. O objetivo para texto normal é contraste mínimo de 4,5:1, conforme WCAG 2.2, critério 1.4.3 (W3C, [s. d.]); os pares aparecem em `docs/DESIGN_SYSTEM.md`. Estados de espera, erro e ausência de resultado são explícitos; o chat usa avisos, rastro e fontes para diferenciar resposta do modelo e consulta ao banco.

@fig screenshots/01-catalogo.png | Figura 4 · Catálogo e sugestões de consulta no navegador, com a aplicação local em execução.
@fig screenshots/02-filtros.png | Figura 5 · Filtro aplicado ao catálogo. As regras não mudam com o filtro visual.
@fig screenshots/03-detalhes.png | Figura 6 · Detalhes da política e suas seções, acessíveis sem a geração de resposta.
@fig screenshots/04-chat.png | Figura 7 · Consulta real ao assistente com fonte e rastreabilidade.
@fig screenshots/05-mobile.png | Figura 8 · Interface em viewport móvel. A dimensão reduzida não representa dispositivos testados além do navegador.
@fig screenshots/06-checklist.png | Figura 9 · Checklist montado a partir da política de integração, sem geração de etapas novas.

@qa

# 6. Segurança, privacidade e governança

| Risco | Controle implementado | Limite / recomendação |
|---|---|---|
| Acesso sem sessão | JWT assinado, prazo de validade e escopo no gateway | Um passe de laboratório não é identidade corporativa. Em produção, usar SSO, RBAC e revogação. |
| Contorno entre serviços | Loopback e token interno separado; rota de protocolos não é pública | Negar entrada em rede; usar TLS, identidades de serviço e políticas de tráfego na implantação. |
| Informação pessoal | Corpus sintético e filtro heurístico de entrada e saída | Regex não implementa DLP nem cobre todos os formatos. Proibir entrada real no piloto. |
| Instruções não autorizadas | Triagem textual, instrução separada de dados e ferramentas fixas | Linguagem indireta e documento envenenado ainda representam riscos. Curar fontes, testar e monitorar. |
| Escrita indevida | Ferramenta única de leitura e parâmetro SQL validado | Em produção, ACL por registro e trilha independente da camada de geração. |
| Erro factual ou viés | Fontes visíveis, abstinência, exemplos e revisão humana | Documento incorreto ou desatualizado também produz resposta incorreta; conteúdo requer responsável. |
| Consumo de recursos | Limites de entrada, contexto/saída, concorrência e timeout | Capacidade depende da máquina; testar filas, carga e metas de serviço antes de ampliar. |

**Política sugerida:** nomear um responsável por área, exigir revisão e aprovação das fontes, preservar versões e trilha de alterações, registrar métricas agregadas sem perguntas brutas, revisar recusas legítimas e publicar canal de correção. A responsabilidade por interpretar exceções continua na área de origem. Controlar finalidade, minimização, acesso e retenção antes de introduzir dados reais. Não se afirma certificação de privacidade nem cobertura exaustiva de risco.

**Validação automatizada:** na estação Windows, passaram 12 testes Python, 55 testes do gateway .NET em Release e 28 testes Angular, além do build de produção do frontend. Os testes de componente e contrato usam dependências substituíveis e não medem qualidade do LLM. A avaliação usa os pesos ONNX e o corpus do protótipo. O navegador verificou, separadamente, UI → gateway → FastAPI e a leitura de protocolo.

# 7. Protocolo experimental e resultados

O conjunto tem {{case_n}} casos sintéticos rotulados antes da execução: políticas, checklist, protocolo, falta de evidência e guardrails. Para comparar recuperação e prompts, usa-se o mesmo subconjunto de políticas e perguntas sem evidência. Checklist e protocolo são avaliados no fluxo completo, mas não entram no contraste generativo; ambos usam rotas determinísticas. A versão sem RAG mantém o prompt simples para não instruir o modelo a usar referências que não recebeu. Comparar **RAG estrito** e **RAG + prompt simples** isola a instrução do sistema. O contraste com e sem RAG inclui tanto o contexto recuperado quanto a decisão de abster-se pelo limiar. O filtro é testado separadamente, somente em casos sintéticos e sem opção de desativação na API.

**Calibração exploratória:** o primeiro ensaio (`experiments/calibracao-inicial/`) usou limiar 0,79, uma rota de checklist generativa e outro filtro. Os dois casos sem base receberam resposta. Seus melhores cossenos observados foram 0,802 e 0,857; o menor entre as consultas com documento esperado foi 0,862. O limiar subiu para 0,86, e a mesma amostra foi reexecutada. Esse intervalo estreito não garante separação em novas perguntas; o segundo ensaio é um reteste na mesma amostra, não generalização nem comparação causal entre as duas versões do agente.

**Métricas:** acerto lexical = estado esperado e todos os padrões mínimos; Top-1/Hit@3 = documento e, se especificada, seção esperada na posição 1/entre as três primeiras; fonte exibida = ID e seção no retorno; mediana computada a partir do tempo do agente, sem transporte navegador; tokens medidos por variante. Uma resposta pode atingir padrões e ainda conter erro, ou falhar por paráfrase correta. A amostra controlada não constitui estimativa de desempenho populacional.

@results

@fig experiments/comparacao.png | Figura 10 · Acerto por critérios lexicais nos mesmos casos de política e fora do escopo. Dados da execução local.

@analysis

As duas consultas de checklist passaram, com 0 tokens de geração e latência de 24,09 e 69,78 ms no agente. Já na pergunta sobre incidente crítico de TI, a busca priorizou o prazo de retorno de Operações. O modelo respondeu “2 dias úteis”, mas a seção esperada de TI estabelece primeiro retorno em até 1 hora para prioridade crítica. A diferença é operacionalmente relevante: o problema começou na recuperação, não na geração do número. Na pergunta sobre prazo de protocolo em análise, a seção correta foi recuperada, mas a resposta estrita citou o prazo de encerramento. Nesse segundo caso, o erro ocorreu mesmo com a fonte correta. Os exemplos motivam avaliar separadamente recuperação, aderência ao trecho e relevância da resposta.

## Evidência de três cenários

@scenarios

# 8. API, instalação e reprodução

| Método e rota | Acesso | Contrato resumido |
|---|---|---|
| POST `/api/session/demo` | Passe do ambiente | `{passcode}` → `{token, ...}` ou 401 |
| GET `/api/catalog` | Bearer JWT | Documentos e seções aprovados |
| POST `/api/chat` | Bearer JWT | `{message}` → decisão, resposta, fontes, rastro e métricas |
| GET `/swagger` | Local | Interface da API; Authorize com token emitido |
| GET `/internal/protocols/{id}` | Token interno | Leitura de protocolo sintético ou 404 |
| GET `/health`; GET `/catalog`; POST `/ask` | FastAPI local | Prontidão; catálogo/consulta internos autenticados |

**Instalação sem administrador:** Git, Python 3.13, .NET SDK 10 e Node 24.15+ com npm. Na raiz: `py -3.13 -m venv .venv`; `.venv\\Scripts\\python.exe -m pip install -r requirements.txt`; `.venv\\Scripts\\python.exe scripts/fetch_models.py`; `npm.cmd --prefix web ci`; `scripts/start.ps1` a partir de PowerShell. O iniciador mostra o passe da sessão. Abra `http://127.0.0.1:4200`; o Swagger está em `http://127.0.0.1:5086/swagger`.

**Repetição:** siga `README.md` e `docs/OPERACAO.md`. Rode `python -m unittest discover -s tests -v` e `python -m experiments.evaluate --output .local/repeticao` usando a `.venv`, o modelo e as credenciais locais do serviço. `experiments/evidencias/` contém CSV, JSON de respostas e sumário. Diagramas `.mmd` e o gerador de PDF/DOCX permitem regenerar os artefatos. Pesos têm revisão fixa e SHA-256 no instalador; os modelos não são distribuídos no GitHub.

# 9. Bedrock, custos e próximos passos

O Amazon Bedrock disponibiliza modelos de base gerenciados para inferência. A aplicação pode selecionar um modelo admitido pela região/perfil e chamar o Runtime `Converse` via SDK, encaminhando entrada, instrução e parâmetros e lendo uso em tokens. O adaptador prevê um guardrail gerenciado identificado e versionado, separado do filtro heurístico local. A implementação, o Playgrounds e a comparação de modelos em Bedrock não foram executados em conta AWS nesta entrega (AMAZON WEB SERVICES, [s. d.]a, [s. d.]c, [s. d.]d). O roteiro complementar está em `docs/OPERACAO.md`.

O caminho local utiliza Qwen2.5 Instruct de 0,5 bilhão de parâmetros, adaptado para ONNX com pesos quantizados, CPU e decodificação gulosa. É uma configuração de demonstração com baixo consumo de memória; não é equivalente em escala ou qualidade a todos os modelos de base gerenciados (QWEN TEAM, 2024; ONNX COMMUNITY, [s. d.]).

**Custo variável:** usando preços por milhão de tokens, C ≈ entrada/1.000.000 × tarifa de entrada + saída/1.000.000 × tarifa de saída, além de guardrails, armazenamento, rede, observabilidade ou provisionamento quando cabíveis. Limitar `maxTokens`, reduzir casos repetidos e evitar trechos supérfluos ajuda a conter consumo. Temperatura governa amostragem; não é um item tarifário direto. O ensaio não fez chamada à AWS: não há custo AWS observado, mas tempo de CPU e infraestrutura local não são gratuitos. A tabela oficial é a referência de preço por modelo, modo e região (AMAZON WEB SERVICES, [s. d.]b).

**Conclusão:** a contribuição do protótipo é combinar recuperação verificável com um agente que só opera ferramentas autorizadas. Seus resultados demonstram o comportamento na amostra e no ambiente registrados, não autonomia geral. Próximos passos: avaliação cega com mais perguntas e revisores humanos, melhorar limiar e abstenção por domínio, detecção de contradições, autorização por documento e teste econômico em AWS Academy, se houver acesso e orçamento.

# 10. Rastreabilidade e entrega

| Enunciado (p. 3–4) | Peso | Evidência |
|---|---|---|
| Ação 1 · passos 1–4 | 20% | Seções 1–3, base `knowledge/`, arquitetura |
| Ação 2 · passos 5–9 | 25% | Indexação E5, busca, resposta com trechos e avaliação |
| Ação 3 · passos 10–14 | 25% | Três ferramentas, fluxo de sequência e cenários |
| Ação 4 · passos 15–18 | 15% | Riscos, controles, custos, resultados e melhorias |
| Qualidade da documentação | 15% | Relatório, figuras, código, instruções e dados brutos |
| Ação 5 · passo 19 | — | O estudante deve enviar o PDF no AVA, conforme prazo e formato da atividade |

O passo 19 menciona “arquivo compactado”, mas especifica a extensão `.pdf`. O artefato principal é PDF. Se o AVA exigir ZIP, use-o como embalagem e mantenha o PDF nomeado como `seunomecompleto_desafiosprint06.pdf` no interior; não renomeie um ZIP como PDF. O enunciado não foi redistribuído no repositório público.

**Declaração de transparência:** foram utilizadas ferramentas de IA generativa no apoio à implementação, na documentação e na automação da revisão. A atividade é individual; o estudante deve revisar, reproduzir e apresentar o funcionamento sob as regras do docente.

@repo

# Referências

@refs
