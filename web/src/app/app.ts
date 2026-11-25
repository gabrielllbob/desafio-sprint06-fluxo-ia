import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { Announcer } from './core/announcer';
import { AuthStore } from './core/auth.store';
import { findSourceTarget } from './core/catalog-filter';
import { CatalogStore } from './core/catalog.store';
import { ChatStore } from './core/chat.store';
import { CatalogDocument, ChatSource } from './core/models';
import { STATUS_META } from './core/presentation';
import { AccessForm } from './features/access/access-form';
import { CatalogPanel, DocumentOpenEvent } from './features/catalog/catalog-panel';
import { DocumentDialog } from './features/catalog/document-dialog';
import { SourceOpenEvent } from './features/chat/answer-card';
import { ChatPanel } from './features/chat/chat-panel';
import { Icon } from './ui/icon';

/** Shell da estação de trabalho: cabeçalho, acesso, chat, catálogo e diálogo de detalhes. */
@Component({
  selector: 'app-root',
  imports: [AccessForm, ChatPanel, CatalogPanel, DocumentDialog, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly auth = inject(AuthStore);
  protected readonly catalog = inject(CatalogStore);
  protected readonly chat = inject(ChatStore);
  protected readonly announcer = inject(Announcer);

  protected readonly online = signal(typeof navigator === 'undefined' ? true : navigator.onLine);
  protected readonly dialogDoc = signal<CatalogDocument | null>(null);
  protected readonly dialogSection = signal<string | null>(null);
  private returnFocus: HTMLElement | null = null;

  /** Função estável passada ao chat para decidir se a fonte pode abrir o catálogo. */
  protected readonly canOpenSource = (source: ChatSource): boolean =>
    findSourceTarget(this.catalog.documents(), source) !== null;

  constructor() {
    // Sessão iniciada → carrega catálogo; sessão encerrada → limpa estado sensível.
    effect(() => {
      const authenticated = this.auth.isAuthenticated();
      untracked(() => {
        if (authenticated) {
          this.catalog.load();
        } else {
          this.catalog.reset();
          this.chat.reset();
          this.dialogDoc.set(null);
        }
      });
    });

    // Anuncia mudanças de estado do chat na região aria-live.
    effect(() => {
      const turn = this.chat.lastTurn();
      if (!turn) return;
      untracked(() => {
        if (turn.state === 'pending') this.announcer.announce('Consultando o assistente…');
        else if (turn.state === 'error') this.announcer.announce(`Erro: ${turn.error?.title ?? 'falha na consulta'}.`);
        else if (turn.response)
          this.announcer.announce(
            `Resposta recebida: ${STATUS_META[turn.response.status].label}. ${turn.response.sources.length} fontes.`,
          );
      });
    });

    effect(() => {
      const state = this.catalog.state();
      untracked(() => {
        if (state === 'ready') this.announcer.announce(`Catálogo carregado com ${this.catalog.documents().length} documentos.`);
        if (state === 'error') this.announcer.announce('Falha ao carregar o catálogo.');
      });
    });

    if (typeof window !== 'undefined') {
      const update = () => {
        this.online.set(navigator.onLine);
        this.announcer.announce(navigator.onLine ? 'Conexão de rede restabelecida.' : 'Sem conexão de rede.');
      };
      window.addEventListener('online', update);
      window.addEventListener('offline', update);
      inject(DestroyRef).onDestroy(() => {
        window.removeEventListener('online', update);
        window.removeEventListener('offline', update);
      });
    }
  }

  protected openDocument(event: DocumentOpenEvent): void {
    this.returnFocus = event.trigger;
    this.dialogSection.set(event.sectionId);
    this.dialogDoc.set(event.document);
  }

  protected openSource(event: SourceOpenEvent): void {
    const target = findSourceTarget(this.catalog.documents(), event.source);
    if (!target) return;
    this.openDocument({ document: target.document, sectionId: target.sectionId, trigger: event.trigger });
  }

  protected onDialogClosed(): void {
    this.dialogDoc.set(null);
    this.dialogSection.set(null);
    const origin = this.returnFocus;
    this.returnFocus = null;
    if (origin?.isConnected) queueMicrotask(() => origin.focus());
  }

  protected signOut(): void {
    this.auth.signOut();
    this.announcer.announce('Sessão encerrada.');
  }
}
