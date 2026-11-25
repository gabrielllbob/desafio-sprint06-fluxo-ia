import { CatalogDocument, ChatSource } from './models';

export interface AreaCount {
  area: string;
  count: number;
}

export interface SourceTarget {
  document: CatalogDocument;
  sectionId: string | null;
}

/** Normaliza para comparação: minúsculas, sem acentos e sem espaços extras. */
export function normalizeText(value: string): string {
  return value
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLocaleLowerCase('pt-BR')
    .replace(/\s+/g, ' ')
    .trim();
}

export function collectAreas(docs: readonly CatalogDocument[]): AreaCount[] {
  const counts = new Map<string, number>();
  for (const doc of docs) counts.set(doc.area, (counts.get(doc.area) ?? 0) + 1);
  return [...counts.entries()]
    .map(([area, count]) => ({ area, count }))
    .sort((a, b) => a.area.localeCompare(b.area, 'pt-BR'));
}

function searchableText(doc: CatalogDocument): string {
  return normalizeText(
    [doc.title, doc.area, doc.summary, ...doc.sections.flatMap((s) => [s.title, s.text])].join(' '),
  );
}

/** Filtra por área (exata) e por todos os termos da busca, sem diferenciar acentos. */
export function filterCatalog(
  docs: readonly CatalogDocument[],
  query: string,
  area: string | null,
): CatalogDocument[] {
  const terms = normalizeText(query).split(' ').filter(Boolean);
  return docs.filter((doc) => {
    if (area !== null && doc.area !== area) return false;
    if (terms.length === 0) return true;
    const haystack = searchableText(doc);
    return terms.every((term) => haystack.includes(term));
  });
}

/** Relaciona uma fonte citada pelo agente ao documento e seção do catálogo. */
export function findSourceTarget(docs: readonly CatalogDocument[], source: ChatSource): SourceTarget | null {
  const [idPart, sectionPart] = source.id.split('#');
  const title = normalizeText(source.title ?? '');
  const document =
    docs.find((d) => d.id === source.id) ??
    docs.find((d) => d.id === idPart) ??
    (title ? docs.find((d) => normalizeText(d.title) === title) : undefined);
  if (!document) return null;

  const wanted = [sectionPart, source.section].filter((v): v is string => !!v).map(normalizeText);
  const section = document.sections.find(
    (s) => wanted.includes(normalizeText(s.id)) || wanted.includes(normalizeText(s.title)),
  );
  return { document, sectionId: section?.id ?? null };
}
