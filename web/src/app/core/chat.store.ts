import { computed, inject, Injectable, signal } from '@angular/core';
import { ApiService } from './api.service';
import { describeHttpError } from './chat-response';
import { ChatResponse, ErrorInfo } from './models';

export const MAX_QUESTION_LENGTH = 1000;

export interface ChatTurn {
  id: number;
  question: string;
  askedAt: Date;
  state: 'pending' | 'done' | 'error';
  response?: ChatResponse;
  error?: ErrorInfo;
}

/** Estado da conversa com o agente, baseado em signals. */
@Injectable({ providedIn: 'root' })
export class ChatStore {
  private readonly api = inject(ApiService);
  private readonly _turns = signal<ChatTurn[]>([]);
  private nextId = 1;
  private generation = 0;

  readonly turns = this._turns.asReadonly();
  readonly pending = computed(() => this._turns().some((t) => t.state === 'pending'));
  readonly lastTurn = computed(() => this._turns().at(-1) ?? null);

  /** Envia uma pergunta. Retorna false se vazia ou se já houver consulta em andamento. */
  ask(raw: string): boolean {
    const question = raw.trim().slice(0, MAX_QUESTION_LENGTH);
    if (!question || this.pending()) return false;
    const turn: ChatTurn = { id: this.nextId++, question, askedAt: new Date(), state: 'pending' };
    this._turns.update((turns) => [...turns, turn]);
    this.send(turn.id, question);
    return true;
  }

  retry(id: number): void {
    const turn = this._turns().find((t) => t.id === id);
    if (!turn || turn.state !== 'error' || this.pending()) return;
    this.patch(id, { state: 'pending', error: undefined });
    this.send(id, turn.question);
  }

  reset(): void {
    this.generation++;
    this._turns.set([]);
  }

  private send(id: number, question: string): void {
    const generation = this.generation;
    this.api.chat(question).subscribe({
      next: (response) => generation === this.generation && this.patch(id, { state: 'done', response }),
      error: (err: unknown) =>
        generation === this.generation && this.patch(id, { state: 'error', error: describeHttpError(err) }),
    });
  }

  private patch(id: number, changes: Partial<ChatTurn>): void {
    this._turns.update((turns) => turns.map((t) => (t.id === id ? { ...t, ...changes } : t)));
  }
}
