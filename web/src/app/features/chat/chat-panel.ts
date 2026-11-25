import { ChangeDetectionStrategy, Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { ChatStore, MAX_QUESTION_LENGTH } from '../../core/chat.store';
import { ChatSource } from '../../core/models';
import { Icon } from '../../ui/icon';
import { AnswerCard, SourceOpenEvent } from './answer-card';

export const DEMO_QUESTIONS = [
  { tag: 'Política', icon: 'book', text: 'Qual é o prazo para pedir reembolso de uma viagem?' },
  { tag: 'Protocolo', icon: 'search', text: 'Qual é a situação do protocolo HZ-1042?' },
  { tag: 'Checklist', icon: 'check', text: 'Monte um checklist para a integração de um novo colaborador.' },
] as const;

/** Coluna principal: sugestões, histórico de respostas e composição da pergunta. */
@Component({
  selector: 'app-chat-panel',
  imports: [Icon, AnswerCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chat-panel.html',
  styleUrl: './chat-panel.css',
})
export class ChatPanel {
  protected readonly chat = inject(ChatStore);
  readonly canOpen = input<(source: ChatSource) => boolean>(() => false);
  readonly openSource = output<SourceOpenEvent>();

  protected readonly suggestions = DEMO_QUESTIONS;
  protected readonly maxLength = MAX_QUESTION_LENGTH;
  protected readonly draft = signal('');
  private readonly textarea = viewChild.required<ElementRef<HTMLTextAreaElement>>('questionInput');

  protected onInput(event: Event): void {
    this.draft.set((event.target as HTMLTextAreaElement).value);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) this.submit(event);
  }

  protected ask(question: string): void {
    if (this.chat.ask(question)) this.draft.set('');
  }

  protected submit(event: Event): void {
    event.preventDefault();
    if (!this.draft().trim()) {
      this.textarea().nativeElement.focus();
      return;
    }
    this.ask(this.draft());
  }

  protected focusInput(): void {
    this.textarea().nativeElement.focus();
  }
}
