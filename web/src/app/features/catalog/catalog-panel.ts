import { ChangeDetectionStrategy, Component, inject, output } from '@angular/core';
import { CatalogStore } from '../../core/catalog.store';
import { CatalogDocument } from '../../core/models';
import { Icon } from '../../ui/icon';

export interface DocumentOpenEvent {
  document: CatalogDocument;
  sectionId: string | null;
  trigger: HTMLElement;
}

/** Catálogo lateral com busca, filtro por área e cards de documentos. */
@Component({
  selector: 'app-catalog-panel',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './catalog-panel.html',
  styleUrl: './catalog-panel.css',
})
export class CatalogPanel {
  protected readonly catalog = inject(CatalogStore);
  readonly openDocument = output<DocumentOpenEvent>();

  protected onSearch(event: Event): void {
    this.catalog.query.set((event.target as HTMLInputElement).value);
  }

  protected open(document: CatalogDocument, event: Event): void {
    this.openDocument.emit({ document, sectionId: null, trigger: event.currentTarget as HTMLElement });
  }
}
