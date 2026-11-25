import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { parseAnswer } from '../../core/chat-response';
import { ChatResponse, ChatSource } from '../../core/models';
import {
  formatLatency,
  formatNumber,
  formatScore,
  scorePercent,
  STATUS_META,
  toolLabel,
} from '../../core/presentation';
import { Icon } from '../../ui/icon';

export interface SourceOpenEvent {
  source: ChatSource;
  trigger: HTMLElement;
}

/** Painel de resposta: status, texto estruturado, fontes expansíveis, rastro e métricas. */
@Component({
  selector: 'app-answer-card',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './answer-card.html',
  styleUrl: './answer-card.css',
})
export class AnswerCard {
  readonly response = input.required<ChatResponse>();
  readonly turnId = input.required<number>();
  /** Ids de fonte que podem ser abertas no catálogo carregado. */
  readonly canOpen = input<(source: ChatSource) => boolean>(() => false);
  readonly openSource = output<SourceOpenEvent>();

  protected readonly meta = computed(() => STATUS_META[this.response().status]);
  protected readonly blocks = computed(() => parseAnswer(this.response().answer));
  protected readonly tool = computed(() => toolLabel(this.response().tool));
  protected readonly latency = computed(() => formatLatency(this.response().latency_ms));
  protected readonly tokens = computed(() => {
    const { input, output } = this.response().usage;
    return { input: formatNumber(input), output: formatNumber(output), total: formatNumber(input + output) };
  });

  protected readonly formatScore = formatScore;
  protected readonly scorePercent = scorePercent;

  protected open(source: ChatSource, event: Event): void {
    this.openSource.emit({ source, trigger: event.currentTarget as HTMLElement });
  }
}
