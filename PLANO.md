# Fluxo IA | Plano do desafio 06

## Recorte
A Horizonte Atendimento é uma prestadora fictícia de suporte operacional. Normas de RH, TI e operações estão dispersas; uma resposta incorreta gera atraso ou retrabalho. Um assistente de consulta oferece respostas em português com evidência verificável. Não substitui RH, autoriza despesas nem envia dados a sistemas externos. A base é inteiramente sintética.

| Critério | Peso | Evidência planejada |
|---|---:|---|
| Planejamento/modelagem | 20% | Problema, requisitos, catálogo documental, arquitetura e rastreabilidade |
| RAG | 25% | Ingestão por seção, embeddings multilíngues, similaridade, citações, comparação sem contexto |
| Agente | 25% | Roteamento limitado: pesquisar política, consultar protocolo, preparar checklist; três cenários |
| Segurança/governança | 15% | JWT de demonstração, filtros, isolamento local, orçamento de tokens, riscos residuais |
| Documentação/resultados | 15% | Relatório, capturas reais, resultados reproduzíveis, referências, GitHub |

## Camadas e interfaces
- Angular 22: uma área de trabalho com catálogo filtrável, detalhes documentais e chat com fontes/rastro.
- ASP.NET Core 10: controller → serviço → repositório SQLite; credencial local por variável e JWT de escopo fixo; Swagger em `/swagger`.
- FastAPI: índice vetorial em memória, E5 multilíngue, agente restrito e geração Qwen 2.5 via ONNX Runtime em CPU; adaptador opcional Amazon Bedrock Converse.
- SQLite: protocolos sintéticos, consultados somente por ID parametrizado. Documentos Markdown aprovados, sem upload, rede externa ou escrita pelo agente.

| Rota | Camada | Finalidade |
|---|---|---|
| `POST /api/session/demo` | .NET | Emitir JWT local mediante passe de demonstração |
| `GET /api/catalog` | .NET | Catálogo e seções de políticas |
| `POST /api/chat` | .NET | Consultar o agente com JWT |
| `GET /swagger` | .NET | Explorar contrato |
| `GET /health`, `GET /catalog`, `POST /ask` | Python | Prontidão, catálogo e consulta interna |

## Validação
Nos casos de política, comparar o mesmo modelo sem recuperação e com recuperação (fixar temperatura e limite de tokens), e comparar estilos de prompt. Avaliar fontes por posição, respostas por requisitos explícitos, recusas e latência; separar cenários usados na calibração. O guardrail pode ser comparado em procedimento local de avaliação, não por chave pública de desativação. Fluxo operacional, implantação produtiva, SSO, arquivos reais e Playgrounds Bedrock ficam fora da demonstração local; exercício complementar documentado, sem afirmar execução na nuvem.
