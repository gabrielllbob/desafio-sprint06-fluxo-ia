import { HttpErrorResponse } from '@angular/common/http';
import { CHAT_STATUSES, ChatResponse, ChatSource, ChatStatus, ErrorInfo } from './models';

type Raw = Record<string, unknown>;

const isRecord = (v: unknown): v is Raw => typeof v === 'object' && v !== null && !Array.isArray(v);
const str = (v: unknown, fallback = ''): string => (typeof v === 'string' ? v : fallback);
const num = (v: unknown): number => (typeof v === 'number' && Number.isFinite(v) ? v : 0);

function normalizeSource(raw: unknown): ChatSource | null {
  if (!isRecord(raw)) return null;
  return {
    id: str(raw['id']),
    title: str(raw['title'], 'Documento sem título'),
    section: str(raw['section']),
    excerpt: str(raw['excerpt']),
    score: num(raw['score']),
  };
}

/** Converte o JSON recebido em um ChatResponse seguro para a interface. */
export function normalizeChatResponse(raw: unknown): ChatResponse {
  const r = isRecord(raw) ? raw : {};
  const status = CHAT_STATUSES.includes(r['status'] as ChatStatus) ? (r['status'] as ChatStatus) : 'unknown';
  const usage = isRecord(r['usage']) ? r['usage'] : {};
  return {
    status,
    answer: str(r['answer']),
    tool: typeof r['tool'] === 'string' && r['tool'] ? r['tool'] : null,
    sources: Array.isArray(r['sources'])
      ? r['sources'].map(normalizeSource).filter((s): s is ChatSource => s !== null)
      : [],
    trace: Array.isArray(r['trace']) ? r['trace'].filter((t): t is string => typeof t === 'string') : [],
    model: str(r['model']),
    usage: { input: num(usage['input']), output: num(usage['output']) },
    latency_ms: num(r['latency_ms']),
  };
}

function problemDetail(err: HttpErrorResponse): string | null {
  const body: unknown = err.error;
  if (typeof body === 'string' && body.trim() && body.length < 300 && !body.trim().startsWith('<')) return body.trim();
  if (isRecord(body)) {
    const detail = str(body['detail']) || str(body['message']) || str(body['title']);
    return detail || null;
  }
  return null;
}

/** Traduz falhas HTTP em mensagens acionáveis em português. */
export function describeHttpError(error: unknown): ErrorInfo {
  if (!(error instanceof HttpErrorResponse)) {
    return { kind: 'server', title: 'Falha inesperada', message: 'Ocorreu um erro inesperado. Tente novamente.', retryable: true };
  }
  const detail = problemDetail(error);
  switch (true) {
    case error.status === 0:
      return {
        kind: 'network',
        title: 'Sem conexão com a API',
        message: 'Não foi possível contatar o serviço local. Verifique se a API está em execução e tente novamente.',
        retryable: true,
      };
    case error.status === 401 || error.status === 403:
      return {
        kind: 'unauthorized',
        title: 'Sessão encerrada',
        message: 'Sua sessão de demonstração expirou ou não é válida. Informe o passe novamente.',
        retryable: false,
      };
    case error.status === 429:
      return {
        kind: 'rate-limited',
        title: 'Limite de uso atingido',
        message: detail ?? 'O orçamento de consultas foi atingido. Aguarde alguns instantes e tente novamente.',
        retryable: true,
      };
    case error.status === 400 || error.status === 413 || error.status === 422:
      return {
        kind: 'invalid',
        title: 'Pergunta não aceita',
        message: detail ?? 'Revise a pergunta e envie novamente.',
        retryable: false,
      };
    case error.status === 502 || error.status === 503 || error.status === 504:
      return {
        kind: 'unavailable',
        title: 'Assistente indisponível',
        message: 'O serviço de IA está iniciando ou temporariamente indisponível. Tente novamente em instantes.',
        retryable: true,
      };
    default:
      return {
        kind: 'server',
        title: 'Erro no servidor',
        message: `A API respondeu com o código ${error.status}. Tente novamente.`,
        retryable: true,
      };
  }
}

export interface AnswerListItem {
  text: string;
  check: boolean;
}

export type AnswerBlock =
  | { kind: 'paragraph'; text: string }
  | { kind: 'list'; ordered: boolean; items: AnswerListItem[] };

const BULLET = /^\s*[-*•]\s+(?:\[( |x|X)\]\s+)?(.*)$/;
const ORDERED = /^\s*\d+[.)]\s+(.*)$/;

const stripInline = (text: string): string => text.replace(/\*\*(.+?)\*\*/g, '$1').replace(/__(.+?)__/g, '$1').trim();

/**
 * Converte a resposta textual em blocos estruturados (parágrafos e listas).
 * O texto é sempre renderizado por interpolação — nenhum HTML é interpretado.
 */
export function parseAnswer(text: string): AnswerBlock[] {
  const blocks: AnswerBlock[] = [];
  let list: Extract<AnswerBlock, { kind: 'list' }> | null = null;

  for (const line of text.split(/\r?\n/)) {
    if (!line.trim()) {
      list = null;
      continue;
    }
    const bullet = BULLET.exec(line);
    const ordered = bullet ? null : ORDERED.exec(line);
    if (bullet || ordered) {
      const isOrdered = !!ordered;
      if (!list || list.ordered !== isOrdered) {
        list = { kind: 'list', ordered: isOrdered, items: [] };
        blocks.push(list);
      }
      list.items.push(
        bullet ? { text: stripInline(bullet[2]), check: bullet[1] !== undefined } : { text: stripInline(ordered![1]), check: false },
      );
      continue;
    }
    list = null;
    blocks.push({ kind: 'paragraph', text: stripInline(line) });
  }
  return blocks;
}
