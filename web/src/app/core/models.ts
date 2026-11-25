/** Contratos da API Fluxo IA (camada .NET exposta em /api). */

export interface SessionRequest {
  passcode: string;
}

export interface SessionResponse {
  token: string;
}

export interface CatalogSection {
  id: string;
  title: string;
  text: string;
}

export interface CatalogDocument {
  id: string;
  title: string;
  area: string;
  summary: string;
  version: string;
  sections: CatalogSection[];
}

export const CHAT_STATUSES = ['answered', 'unknown', 'blocked', 'unavailable', 'clarify'] as const;
export type ChatStatus = (typeof CHAT_STATUSES)[number];

export interface ChatRequest {
  message: string;
}

export interface ChatSource {
  id: string;
  title: string;
  section: string;
  excerpt: string;
  score: number;
}

export interface ChatUsage {
  input: number;
  output: number;
}

export interface ChatResponse {
  status: ChatStatus;
  answer: string;
  tool: string | null;
  sources: ChatSource[];
  trace: string[];
  model: string;
  usage: ChatUsage;
  latency_ms: number;
}

export type ErrorKind = 'network' | 'unauthorized' | 'unavailable' | 'rate-limited' | 'invalid' | 'server';

export interface ErrorInfo {
  kind: ErrorKind;
  title: string;
  message: string;
  retryable: boolean;
}

export type LoadState = 'idle' | 'loading' | 'ready' | 'error';
