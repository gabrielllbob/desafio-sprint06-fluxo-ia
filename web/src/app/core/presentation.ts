import { ChatStatus } from './models';
import { IconName } from '../ui/icon';

export type Tone = 'success' | 'info' | 'warning' | 'danger';

export interface StatusMeta {
  label: string;
  description: string;
  tone: Tone;
  icon: IconName;
}

/** Cada status combina texto + ícone + cor (nunca apenas cor). */
export const STATUS_META: Record<ChatStatus, StatusMeta> = {
  answered: {
    label: 'Respondido com evidência',
    description: 'Resposta fundamentada nas fontes listadas abaixo.',
    tone: 'success',
    icon: 'check',
  },
  clarify: {
    label: 'Precisa de mais detalhes',
    description: 'Reformule ou complemente a pergunta para que o assistente possa ajudar.',
    tone: 'info',
    icon: 'question',
  },
  unknown: {
    label: 'Sem evidência suficiente',
    description: 'As políticas aprovadas não cobrem este assunto. Procure a área responsável.',
    tone: 'warning',
    icon: 'search',
  },
  blocked: {
    label: 'Fora do escopo permitido',
    description: 'A solicitação foi recusada pelas regras de governança do assistente.',
    tone: 'danger',
    icon: 'shield',
  },
  unavailable: {
    label: 'Modelo indisponível',
    description: 'O modelo de linguagem não respondeu. Tente novamente em instantes.',
    tone: 'danger',
    icon: 'cloud-off',
  },
};

const TOOL_LABELS: Record<string, string> = {
  buscar_politica: 'Pesquisar política',
  consultar_protocolo: 'Consultar protocolo',
  montar_checklist: 'Preparar checklist',
  nenhuma: 'Nenhuma ferramenta',
  search_policy: 'Pesquisar política',
  search_policies: 'Pesquisar política',
  policy_search: 'Pesquisar política',
  rag: 'Pesquisar política',
  lookup_protocol: 'Consultar protocolo',
  get_protocol: 'Consultar protocolo',
  protocol_status: 'Consultar protocolo',
  protocol_lookup: 'Consultar protocolo',
  build_checklist: 'Preparar checklist',
  prepare_checklist: 'Preparar checklist',
  checklist: 'Preparar checklist',
};

export function toolLabel(tool: string | null): string {
  if (!tool) return 'Nenhuma ferramenta';
  return TOOL_LABELS[tool.toLowerCase()] ?? tool;
}

const numberFmt = new Intl.NumberFormat('pt-BR');
const secondsFmt = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
const scoreFmt = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export const formatNumber = (value: number): string => numberFmt.format(value);
export const formatLatency = (ms: number): string => (ms < 1000 ? `${Math.round(ms)} ms` : `${secondsFmt.format(ms / 1000)} s`);
export const formatScore = (score: number): string => scoreFmt.format(score);
export const scorePercent = (score: number): number => Math.round(Math.min(Math.max(score, 0), 1) * 100);
