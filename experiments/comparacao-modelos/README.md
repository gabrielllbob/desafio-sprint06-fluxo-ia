# Comparação complementar — Qwen2.5 local (ONNX)

Esta pasta documenta a seção 7.2 do relatório técnico revisado. O ensaio de 1,5B foi concluído em **1 dez. 2026 (UTC)**, em CPU local. Não houve invocação da AWS. As perguntas, políticas e registros são sintéticos. As saídas brutas são evidência experimental, **não orientações para uso real**.

- [Casos e critérios esperados](../cases.json)
- Ensaio 1,5B: [sumário](sumario.json), [métricas por pergunta](resultados.csv), [respostas e fontes](respostas.json)
- Ensaio original (0,5B): [métricas](../evidencias/resultados.csv) e [respostas](../evidencias/respostas.json)
- [Revisão exata do código e corpus usados](https://github.com/gabrielllbob/desafio-sprint06-fluxo-ia/tree/9305b17ca6cb3164c874622be54b8e0e30a0777d)

No original, selecione `rag_estrito` e apenas os tipos `policy` e `unknown`. São as mesmas 12 perguntas do ensaio de 1,5B. Corpus, codificador, limiar (0,86) e prompt estrito foram mantidos. Os dois geradores tiveram 12/12 estados esperados; o de 0,5B cumpriu todos os critérios lexicais em 4/12 e o de 1,5B em 8/12. São dois tamanhos da mesma família, não um teste entre famílias distintas. As execuções ocorreram em momentos diferentes, sem controle da carga da máquina. As medianas registradas descrevem o tempo interno do agente, não a experiência de uso no navegador. A métrica lexical auxilia a comparação; não valida correção factual, segurança ou generalização.

## Como repetir

Depois de preparar a `.venv` e o codificador conforme o [README](../../README.md), obtenha `onnx/model_q4.onnx` e `tokenizer.json` da [revisão do modelo de 1,5B no Hugging Face](https://huggingface.co/onnx-community/Qwen2.5-1.5B-Instruct/tree/d54957e3af1be04546436e874a60fe386041b244). Coloque ambos diretamente em `.local/onnx-qwen-15/`. O SHA-256 anunciado para `model_q4.onnx` nessa revisão é `70c24509f760fed9a8f50391165c46a87660197028a42c4547763f1c173ddea6`.

Na raiz do projeto, no PowerShell:

```powershell
$env:FLUXO_PROVIDER = 'onnx'
$env:FLUXO_ONNX_DIR = (Resolve-Path .local/onnx-qwen-15).Path
$env:FLUXO_MODEL = 'qwen2.5-1.5b-onnx'
$env:FLUXO_MIN_SCORE = '0.86'
.\.venv\Scripts\python.exe -m experiments.evaluate --modes rag_modelo_alternativo --output .local/repeticao-15b
```

Para usar 0,5B com a mesma seleção, troque o diretório por `.local/onnx-qwen`, o rótulo por `qwen2.5-0.5b-onnx` e use outro diretório de saída. O modo seleciona apenas perguntas de política e sem evidência, portanto não precisa consultar protocolos no gateway.
