import { HttpErrorResponse } from '@angular/common/http';
import { describeHttpError, normalizeChatResponse, parseAnswer } from './chat-response';

describe('normalizeChatResponse', () => {
  it('mantém um payload completo', () => {
    const result = normalizeChatResponse({
      status: 'answered',
      answer: 'Até 30 dias.',
      tool: 'search_policy',
      sources: [{ id: 'pol-viagens', title: 'Viagens', section: 'Prazo', excerpt: 'até 30 dias', score: 0.91 }],
      trace: ['rota: política'],
      model: 'qwen',
      usage: { input: 120, output: 30 },
      latency_ms: 840,
    });
    expect(result.status).toBe('answered');
    expect(result.sources[0].score).toBe(0.91);
    expect(result.usage).toEqual({ input: 120, output: 30 });
  });

  it('aplica padrões seguros para campos ausentes ou inválidos', () => {
    const result = normalizeChatResponse({ status: 'estranho', answer: 42 });
    expect(result.status).toBe('unknown');
    expect(result.answer).toBe('');
    expect(result.sources).toEqual([]);
    expect(result.trace).toEqual([]);
    expect(result.tool).toBeNull();
    expect(result.usage).toEqual({ input: 0, output: 0 });
    expect(result.latency_ms).toBe(0);
  });
});

describe('describeHttpError', () => {
  it('classifica erros de rede, sessão e indisponibilidade', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 0 })).kind).toBe('network');
    expect(describeHttpError(new HttpErrorResponse({ status: 401 })).kind).toBe('unauthorized');
    const unavailable = describeHttpError(new HttpErrorResponse({ status: 503 }));
    expect(unavailable.kind).toBe('unavailable');
    expect(unavailable.retryable).toBe(true);
  });

  it('usa o detalhe de ProblemDetails em erros de validação', () => {
    const err = new HttpErrorResponse({ status: 400, error: { title: 'Inválido', detail: 'Mensagem muito longa.' } });
    const info = describeHttpError(err);
    expect(info.kind).toBe('invalid');
    expect(info.message).toContain('Mensagem muito longa.');
    expect(info.retryable).toBe(false);
  });
});

describe('parseAnswer', () => {
  it('separa parágrafos e listas', () => {
    const blocks = parseAnswer('Checklist:\n- Criar conta\n- [ ] Entregar crachá\n\n1. Agendar\n2. Treinar\nFim.');
    expect(blocks).toEqual([
      { kind: 'paragraph', text: 'Checklist:' },
      { kind: 'list', ordered: false, items: [{ text: 'Criar conta', check: false }, { text: 'Entregar crachá', check: true }] },
      { kind: 'list', ordered: true, items: [{ text: 'Agendar', check: false }, { text: 'Treinar', check: false }] },
      { kind: 'paragraph', text: 'Fim.' },
    ]);
  });

  it('remove marcadores de negrito markdown sem interpretar HTML', () => {
    expect(parseAnswer('**Prazo:** <b>30</b> dias')).toEqual([{ kind: 'paragraph', text: 'Prazo: <b>30</b> dias' }]);
  });

  it('retorna lista vazia para texto vazio', () => {
    expect(parseAnswer('   ')).toEqual([]);
  });
});
