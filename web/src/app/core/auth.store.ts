import { computed, Injectable, signal } from '@angular/core';

/**
 * Guarda o JWT de demonstração exclusivamente em memória (signal).
 * Nada é gravado em localStorage, sessionStorage ou cookies: recarregar a aba encerra a sessão.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly _token = signal<string | null>(null);
  private readonly _notice = signal<string | null>(null);

  readonly token = this._token.asReadonly();
  readonly notice = this._notice.asReadonly();
  readonly isAuthenticated = computed(() => this._token() !== null);

  signIn(token: string): void {
    this._token.set(token);
    this._notice.set(null);
  }

  signOut(): void {
    this._token.set(null);
    this._notice.set('Sessão encerrada. O token foi descartado da memória.');
  }

  expire(): void {
    if (this._token() === null) return;
    this._token.set(null);
    this._notice.set('Sua sessão expirou. Informe o passe novamente para continuar.');
  }
}
