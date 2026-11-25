"""Ingestão por seção e índice vetorial para um catálogo sintético aprovado."""
from dataclasses import dataclass, asdict
from math import hypot, isfinite
from pathlib import Path
import re


@dataclass(frozen=True)
class Section:
    id: str
    title: str
    text: str


@dataclass(frozen=True)
class Document:
    id: str
    title: str
    area: str
    summary: str
    version: str
    sections: tuple[Section, ...]


@dataclass(frozen=True)
class Hit:
    doc: Document
    section: Section
    score: float

    def source(self):
        return dict(id=self.doc.id, title=self.doc.title, section=self.section.title,
                    excerpt=self.section.text, score=round(self.score, 4))


def load_documents(directory: Path) -> list[Document]:
    docs = []
    for path in sorted(directory.glob('*.md')):
        if path.name.lower() == 'readme.md':
            continue
        parts = re.split(r'^## (.+)$', path.read_text(encoding='utf-8-sig'), flags=re.M)
        header = parts[0].strip().splitlines()
        if not header or not header[0].startswith('# ') or len(parts) < 3:
            raise ValueError(f'Cabeçalho ou seções inválidos: {path.name}')
        meta = dict((line.split(':', 1)[0].strip(), line.split(':', 1)[1].strip())
                    for line in header[1:] if ':' in line)
        doc_id = meta.get('ID', '')
        if not re.fullmatch(r'DOC-[A-Z0-9-]+', doc_id) or any(d.id == doc_id for d in docs):
            raise ValueError(f'ID inválido ou duplicado: {path.name}')
        sections = []
        for n, (title, paragraphs) in enumerate(zip(parts[1::2], parts[2::2]), 1):
            excerpt = ' '.join(paragraphs.split())
            if not 1 <= len(excerpt) <= 1100:
                raise ValueError(f'Tamanho de seção inválido: {path.name} #{n}')
            sections.append(Section(f'{doc_id}-{n:02}', title.strip(), excerpt))
        docs.append(Document(doc_id, header[0][2:].strip(), meta['Área'], meta['Resumo'], meta['Versão'], tuple(sections)))
    if not docs:
        raise ValueError('Base de conhecimento vazia.')
    return docs


def unit(vector):
    # A normalização explícita torna produto escalar igual ao cosseno.
    vec = tuple(float(x) for x in vector)
    norm = hypot(*vec)
    if not norm or not isfinite(norm):
        raise ValueError('Vetor nulo ou não finito.')
    return tuple(x / norm for x in vec)


class Index:
    def __init__(self, docs, embed_passages, embed_query):
        self.docs = tuple(docs)
        self.entries = tuple((d, s) for d in docs for s in d.sections)
        passages = [f'{d.title}. {s.title}. {s.text}' for d, s in self.entries]
        self.vectors = tuple(map(unit, embed_passages(passages)))
        if len(self.entries) != len(self.vectors):
            raise ValueError('Número inesperado de vetores.')
        self.embed_query = embed_query

    def catalog(self):
        return [asdict(d) for d in self.docs]

    def search(self, question, k=3):
        query = unit(self.embed_query(question))
        scores = [Hit(d, s, sum(a * b for a, b in zip(query, v, strict=True)))
                  for (d, s), v in zip(self.entries, self.vectors, strict=True)]
        return sorted(scores, key=lambda hit: (-hit.score, hit.section.id))[:k]


def semantic_index(docs, cache_dir):
    from ai.encoder import E5Encoder

    model = E5Encoder(cache_dir)
    return Index(docs, lambda rows: [model.encode(f'passage: {x}') for x in rows],
                 lambda text: model.encode(f'query: {text}'))
