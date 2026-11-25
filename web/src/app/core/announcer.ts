import { Injectable, signal } from '@angular/core';

/** Fila mínima para a região de anúncio (aria-live) global. */
@Injectable({ providedIn: 'root' })
export class Announcer {
  private readonly _message = signal('');
  private timer: ReturnType<typeof setTimeout> | undefined;
  readonly message = this._message.asReadonly();

  announce(message: string): void {
    // Limpa antes para que leitores de tela repitam mensagens idênticas.
    this._message.set('');
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this._message.set(message), 60);
  }
}
