import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { authInterceptor } from './auth.interceptor';
import { AuthStore } from './auth.store';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthStore;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthStore);
  });

  afterEach(() => backend.verify());

  it('anexa o JWT em memória às rotas protegidas', () => {
    auth.signIn('abc.def.ghi');
    http.get('/api/catalog').subscribe();
    const req = backend.expectOne('/api/catalog');
    expect(req.request.headers.get('Authorization')).toBe('Bearer abc.def.ghi');
    req.flush([]);
  });

  it('não envia token na emissão de sessão nem para outras origens', () => {
    auth.signIn('abc.def.ghi');
    http.post('/api/session/demo', {}).subscribe();
    http.get('https://exemplo.invalid/api/catalog').subscribe();
    expect(backend.expectOne('/api/session/demo').request.headers.has('Authorization')).toBe(false);
    expect(backend.expectOne('https://exemplo.invalid/api/catalog').request.headers.has('Authorization')).toBe(false);
    backend.match(() => true).forEach((r) => r.flush({}));
  });

  it('encerra a sessão quando a API responde 401', () => {
    auth.signIn('expirado');
    http.get('/api/catalog').subscribe({ error: () => undefined });
    backend.expectOne('/api/catalog').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.notice()).toContain('expirou');
  });

  it('nunca persiste o token no armazenamento do navegador', () => {
    auth.signIn('somente-memoria');
    const stored = [...Object.values(localStorage), ...Object.values(sessionStorage)].join('|');
    expect(stored).not.toContain('somente-memoria');
  });
});
