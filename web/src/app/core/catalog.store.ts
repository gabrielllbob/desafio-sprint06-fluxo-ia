import { computed, inject, Injectable, signal } from '@angular/core';
import { ApiService } from './api.service';
import { collectAreas, filterCatalog } from './catalog-filter';
import { describeHttpError } from './chat-response';
import { CatalogDocument, ErrorInfo, LoadState } from './models';

/** Catálogo de políticas com busca e filtro por área derivados via computed(). */
@Injectable({ providedIn: 'root' })
export class CatalogStore {
  private readonly api = inject(ApiService);
  private generation = 0;

  readonly documents = signal<CatalogDocument[]>([]);
  readonly state = signal<LoadState>('idle');
  readonly error = signal<ErrorInfo | null>(null);
  readonly query = signal('');
  readonly area = signal<string | null>(null);

  readonly areas = computed(() => collectAreas(this.documents()));
  readonly filtered = computed(() => filterCatalog(this.documents(), this.query(), this.area()));
  readonly hasFilters = computed(() => this.query().trim() !== '' || this.area() !== null);

  load(): void {
    const generation = ++this.generation;
    this.state.set('loading');
    this.error.set(null);
    this.api.getCatalog().subscribe({
      next: (docs) => {
        if (generation !== this.generation) return;
        this.documents.set(docs);
        this.state.set('ready');
      },
      error: (err: unknown) => {
        if (generation !== this.generation) return;
        this.error.set(describeHttpError(err));
        this.state.set('error');
      },
    });
  }

  clearFilters(): void {
    this.query.set('');
    this.area.set(null);
  }

  reset(): void {
    this.generation++;
    this.documents.set([]);
    this.state.set('idle');
    this.error.set(null);
    this.clearFilters();
  }
}
