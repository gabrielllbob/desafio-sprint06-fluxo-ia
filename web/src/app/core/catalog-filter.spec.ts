import { CatalogDocument } from './models';
import { collectAreas, filterCatalog, findSourceTarget, normalizeText } from './catalog-filter';

const docs: CatalogDocument[] = [
  {
    id: 'pol-viagens',
    title: 'Política de Viagens e Reembolsos',
    area: 'Financeiro',
    summary: 'Regras para solicitação de reembolso de despesas de viagem.',
    version: '1.2',
    sections: [
      { id: 'prazo', title: 'Prazo de solicitação', text: 'O pedido deve ser feito em até 30 dias.' },
      { id: 'limites', title: 'Limites', text: 'Hospedagem limitada à tabela vigente.' },
    ],
  },
  {
    id: 'pol-integracao',
    title: 'Integração de Colaboradores',
    area: 'RH',
    summary: 'Etapas de acolhimento de novos colaboradores.',
    version: '2.0',
    sections: [{ id: 'primeiro-dia', title: 'Primeiro dia', text: 'Entrega de crachá e acessos.' }],
  },
  {
    id: 'pol-acessos',
    title: 'Gestão de Acessos',
    area: 'TI',
    summary: 'Concessão e revogação de credenciais.',
    version: '1.0',
    sections: [{ id: 'revogacao', title: 'Revogação', text: 'Acessos são revogados no desligamento.' }],
  },
];

describe('normalizeText', () => {
  it('ignora acentos, caixa e espaços extras', () => {
    expect(normalizeText('  Integração  ')).toBe('integracao');
    expect(normalizeText('SOLICITAÇÃO')).toBe('solicitacao');
  });
});

describe('collectAreas', () => {
  it('lista áreas únicas em ordem alfabética com contagem', () => {
    expect(collectAreas(docs)).toEqual([
      { area: 'Financeiro', count: 1 },
      { area: 'RH', count: 1 },
      { area: 'TI', count: 1 },
    ]);
  });
});

describe('filterCatalog', () => {
  it('retorna tudo sem filtros', () => {
    expect(filterCatalog(docs, '', null)).toHaveLength(3);
  });

  it('filtra por área', () => {
    expect(filterCatalog(docs, '', 'RH').map((d) => d.id)).toEqual(['pol-integracao']);
  });

  it('busca sem acento em título, resumo e seções', () => {
    expect(filterCatalog(docs, 'integracao', null).map((d) => d.id)).toEqual(['pol-integracao']);
    expect(filterCatalog(docs, 'crachá', null).map((d) => d.id)).toEqual(['pol-integracao']);
    expect(filterCatalog(docs, 'reembolso', null).map((d) => d.id)).toEqual(['pol-viagens']);
  });

  it('exige todos os termos da busca', () => {
    expect(filterCatalog(docs, 'reembolso hospedagem', null)).toHaveLength(1);
    expect(filterCatalog(docs, 'reembolso crachá', null)).toHaveLength(0);
  });

  it('combina área e busca', () => {
    expect(filterCatalog(docs, 'acessos', 'TI').map((d) => d.id)).toEqual(['pol-acessos']);
    expect(filterCatalog(docs, 'acessos', 'Financeiro')).toHaveLength(0);
  });
});

describe('findSourceTarget', () => {
  it('localiza documento por id e seção por id ou título', () => {
    const byId = findSourceTarget(docs, { id: 'pol-viagens', title: 'x', section: 'prazo', excerpt: '', score: 1 });
    expect(byId?.document.id).toBe('pol-viagens');
    expect(byId?.sectionId).toBe('prazo');

    const byTitle = findSourceTarget(docs, {
      id: 'outro',
      title: 'Política de Viagens e Reembolsos',
      section: 'Limites',
      excerpt: '',
      score: 1,
    });
    expect(byTitle?.document.id).toBe('pol-viagens');
    expect(byTitle?.sectionId).toBe('limites');
  });

  it('aceita id composto documento#seção', () => {
    const target = findSourceTarget(docs, { id: 'pol-acessos#revogacao', title: '', section: '', excerpt: '', score: 0.5 });
    expect(target?.document.id).toBe('pol-acessos');
    expect(target?.sectionId).toBe('revogacao');
  });

  it('retorna null quando a fonte não está no catálogo', () => {
    expect(findSourceTarget(docs, { id: 'nada', title: 'Nada', section: '', excerpt: '', score: 0 })).toBeNull();
  });
});
