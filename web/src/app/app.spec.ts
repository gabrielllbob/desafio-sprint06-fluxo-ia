import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { authInterceptor } from './core/auth.interceptor';
import { AuthStore } from './core/auth.store';

describe('App (estação de trabalho)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('exibe o formulário de acesso sem sessão', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[data-testid="access-form"]')).not.toBeNull();
    expect(el.querySelector('[data-testid="catalog"]')).toBeNull();
  });

  it('carrega catálogo após a sessão e filtra por área', async () => {
    const fixture = TestBed.createComponent(App);
    const backend = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthStore).signIn('jwt');
    fixture.detectChanges();
    await fixture.whenStable();
    backend.expectOne('/api/catalog').flush([
      { id: 'a', title: 'Viagens', area: 'Financeiro', summary: 's', version: '1', sections: [] },
      { id: 'b', title: 'Integração', area: 'RH', summary: 's', version: '1', sections: [] },
    ]);
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('[data-testid="doc-card"]').length).toBe(2);
    expect(el.querySelectorAll('[data-testid="suggestion"]').length).toBe(3);

    const rh = el.querySelector<HTMLButtonElement>('[data-testid="catalog-area"][data-area="RH"]')!;
    rh.click();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(el.querySelectorAll('[data-testid="doc-card"]').length).toBe(1);
    expect(rh.getAttribute('aria-pressed')).toBe('true');
    backend.verify();
  });
});
