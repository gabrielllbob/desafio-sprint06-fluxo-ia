import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { Announcer } from '../../core/announcer';
import { ApiService } from '../../core/api.service';
import { AuthStore } from '../../core/auth.store';
import { describeHttpError } from '../../core/chat-response';
import { Icon } from '../../ui/icon';

/** Acesso inicial por passe local de demonstração (não é autenticação corporativa). */
@Component({
  selector: 'app-access-form',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './access-form.html',
  styleUrl: './access-form.css',
})
export class AccessForm {
  protected readonly auth = inject(AuthStore);
  private readonly api = inject(ApiService);
  private readonly announcer = inject(Announcer);

  protected readonly passcode = signal('');
  protected readonly reveal = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('passcodeInput');

  protected onInput(event: Event): void {
    this.passcode.set((event.target as HTMLInputElement).value);
    if (this.error()) this.error.set(null);
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const passcode = this.passcode().trim();
    if (!passcode) {
      this.error.set('Informe o passe de demonstração.');
      this.input().nativeElement.focus();
      return;
    }
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.announcer.announce('Validando o passe…');

    this.api.createDemoSession(passcode).subscribe({
      next: ({ token }) => {
        this.busy.set(false);
        if (typeof token !== 'string' || !token) {
          this.error.set('A API não retornou um token válido.');
          return;
        }
        this.passcode.set('');
        this.auth.signIn(token);
        this.announcer.announce('Sessão iniciada. Estação de trabalho carregada.');
      },
      error: (err: unknown) => {
        this.busy.set(false);
        const message =
          err instanceof HttpErrorResponse && (err.status === 401 || err.status === 403)
            ? 'Passe não reconhecido. Confira o valor exibido na inicialização da API.'
            : describeHttpError(err).message;
        this.error.set(message);
        this.announcer.announce(message);
        this.input().nativeElement.focus();
      },
    });
  }
}
