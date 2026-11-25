import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { authInterceptor } from './auth.interceptor';
import { AuthStore } from './auth.store';
import { ChatStore } from './chat.store';

describe('ChatStore', () => {
  let store: ChatStore;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    TestBed.inject(AuthStore).signIn('token');
    store = TestBed.inject(ChatStore);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('ignora perguntas vazias', () => {
    expect(store.ask('   ')).toBe(false);
    expect(store.turns()).toEqual([]);
  });

  it('registra pergunta pendente e resposta normalizada', () => {
    store.ask('Qual é o prazo para pedir reembolso de uma viagem?');
    expect(store.pending()).toBe(true);
    const req = backend.expectOne('/api/chat');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ message: 'Qual é o prazo para pedir reembolso de uma viagem?' });
    req.flush({ status: 'answered', answer: '30 dias', sources: [], trace: [], model: 'm', usage: { input: 1, output: 2 }, latency_ms: 5 });
    expect(store.pending()).toBe(false);
    const turn = store.turns()[0];
    expect(turn.state).toBe('done');
    expect(turn.response?.answer).toBe('30 dias');
  });

  it('impede envio concorrente', () => {
    store.ask('primeira');
    expect(store.ask('segunda')).toBe(false);
    backend.expectOne('/api/chat').flush({ status: 'unknown', answer: '' });
    expect(store.turns()).toHaveLength(1);
  });

  it('marca erro 503 como recuperável e permite nova tentativa', () => {
    store.ask('Qual é a situação do protocolo HZ-1042?');
    backend.expectOne('/api/chat').flush({}, { status: 503, statusText: 'Service Unavailable' });
    const failed = store.turns()[0];
    expect(failed.state).toBe('error');
    expect(failed.error?.kind).toBe('unavailable');

    store.retry(failed.id);
    expect(store.turns()[0].state).toBe('pending');
    backend.expectOne('/api/chat').flush({ status: 'answered', answer: 'Em análise', sources: [], trace: [] });
    expect(store.turns()[0].state).toBe('done');
    expect(store.turns()).toHaveLength(1);
  });

  it('limpa o histórico ao reiniciar', () => {
    store.ask('pergunta');
    backend.expectOne('/api/chat').flush({ status: 'answered', answer: 'ok' });
    store.reset();
    expect(store.turns()).toEqual([]);
  });
});
