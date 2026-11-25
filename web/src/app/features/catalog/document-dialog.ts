import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  output,
  viewChild,
} from '@angular/core';
import { CatalogDocument } from '../../core/models';
import { Icon } from '../../ui/icon';

/**
 * Diálogo modal nativo (<dialog>.showModal): foco preso, Esc fecha, fundo inerte.
 * O componente pai devolve o foco ao elemento de origem no evento `closed`.
 */
@Component({
  selector: 'app-document-dialog',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './document-dialog.html',
  styleUrl: './document-dialog.css',
})
export class DocumentDialog {
  readonly document = input<CatalogDocument | null>(null);
  readonly sectionId = input<string | null>(null);
  readonly closed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterRenderEffect(() => {
      const el = this.dialog().nativeElement;
      const doc = this.document();
      const section = this.sectionId();
      if (doc && !el.open) {
        if (typeof el.showModal === 'function') el.showModal();
        else el.setAttribute('open', '');
        const target = section ? el.querySelector<HTMLElement>(`[data-section-id="${CSS.escape(section)}"]`) : null;
        (target ?? el.querySelector<HTMLElement>('.dialog__title'))?.focus();
        target?.scrollIntoView?.({ block: 'start' });
      } else if (!doc && el.open) {
        el.close();
      }
    });
  }

  protected close(): void {
    const el = this.dialog().nativeElement;
    if (el.open && typeof el.close === 'function') el.close();
    else this.closed.emit();
  }

  protected jumpTo(id: string, event: Event): void {
    event.preventDefault();
    const target = this.dialog().nativeElement.querySelector<HTMLElement>(`[data-section-id="${CSS.escape(id)}"]`);
    target?.focus();
    target?.scrollIntoView?.({ block: 'start' });
  }

  protected onBackdrop(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) this.close();
  }
}
