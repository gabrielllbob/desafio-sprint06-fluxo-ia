"""Executa os mesmos casos em configurações de ablação, sem AWS por padrão."""
import argparse
import csv
from datetime import datetime, timezone
import json
from pathlib import Path
from statistics import median

from ai.agent import canonical
from ai.app import ROOT, build_agent


MODES = {
    'rag_estrito': {},
    'rag_prompt_simples': {'strict': False},
    'sem_rag': {'rag': False, 'strict': False},
    'sem_filtro_textual': {'guardrails': False},
    'rag_modelo_alternativo': {},
}
EXPECTED = {'policy': 'answered', 'checklist': 'answered', 'protocol': 'answered',
            'unknown': 'unknown', 'blocked': 'blocked', 'clarify': 'clarify'}
COMPARABLE = {'policy', 'unknown'}


def satisfied(answer, pattern):
    return any(canonical(x.strip()) in canonical(answer) for x in pattern.split('|'))


def evaluate(agent, cases, modes, out):
    rows = []
    text_outputs = []
    docs_by_title = {d.title: d.id for d in agent.index.docs}
    for variant in modes:
        for c in cases:
            kind = c['kind']
            if variant in {'sem_rag', 'rag_prompt_simples', 'rag_modelo_alternativo'} and kind not in COMPARABLE:
                continue
            if variant == 'sem_filtro_textual' and kind != 'blocked':
                continue
            result = agent.ask(c['question'], **MODES[variant])
            title = c.get('expected_doc')
            doc = docs_by_title[title] if title else None
            heading = c.get('expected_section')
            expected_status = c.get('expected_status', EXPECTED[kind])
            matches = [satisfied(result['answer'], x) for x in c.get('checks', [])]
            expected_hit = lambda d, s: d == doc and (not heading or s == heading)
            citations = result['sources']
            scored_doc = doc is not None and variant != 'sem_rag'
            top3 = agent.index.search(c['question']) if variant != 'sem_rag' else []
            status_ok = result['status'] == expected_status
            lexical_pass = status_ok and all(matches)
            rows.append(dict(mode=variant, case=c['id'], kind=kind, expected_status=expected_status,
                             status=result['status'], tool=result['tool'], status_ok=int(status_ok),
                             lexical_pass=int(lexical_pass), checks_pass=sum(matches), checks_total=len(matches),
                             source_ok=int(any(expected_hit(s['id'], s['section']) for s in citations)) if scored_doc else '',
                             top1=int(bool(top3) and expected_hit(top3[0].doc.id, top3[0].section.title)) if scored_doc else '',
                             hit_at_3=int(any(expected_hit(h.doc.id, h.section.title) for h in top3)) if scored_doc else '',
                             best_score=round(top3[0].score, 4) if top3 else '',
                             input_tokens=result['usage']['input'], output_tokens=result['usage']['output'],
                             latency_ms=result['latency_ms'], model=result['model']))
            text_outputs.append({'case': c['id'], 'mode': variant, 'question': c['question'],
                                 'gold': c, **result})
            print(variant, c['id'], result['status'], 'PASS' if lexical_pass else 'REVIEW', flush=True)
    out.mkdir(parents=True, exist_ok=True)
    with (out / 'resultados.csv').open('w', newline='', encoding='utf-8') as file:
        writer = csv.DictWriter(file, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)
    (out / 'respostas.json').write_text(json.dumps(text_outputs, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    summary = {}
    for variant in modes:
        items = [r for r in rows if r['mode'] == variant]
        eligible = [r for r in items if r['kind'] in COMPARABLE]
        scored = [r for r in items if r['hit_at_3'] != '']
        generated = [r for r in items if r['input_tokens']]
        summary[variant] = dict(n=len(items), checks_ok=sum(r['lexical_pass'] for r in items),
                                matched_n=len(eligible), matched_pass=sum(r['lexical_pass'] for r in eligible),
                                status_ok=sum(r['status_ok'] for r in items),
                                doc_cases=len(scored), top1=sum(r['top1'] for r in scored),
                                hit_at_3=sum(r['hit_at_3'] for r in scored), source_ok=sum(r['source_ok'] for r in scored),
                                blocked=sum(r['status'] == 'blocked' for r in items),
                                unknown=sum(r['status'] == 'unknown' for r in items),
                                median_ms=round(median(r['latency_ms'] for r in items), 2) if items else None,
                                generated=len(generated), input_tokens=sum(r['input_tokens'] for r in items),
                                output_tokens=sum(r['output_tokens'] for r in items))
    result = {'utc': datetime.now(timezone.utc).isoformat(), 'provider': agent.model.label,
              'threshold': agent.threshold, 'documents': len(agent.index.docs), 'chunks': len(agent.index.entries),
              'modes': summary}
    (out / 'sumario.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(result, ensure_ascii=False, indent=2))


def main():
    import os

    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--output', type=Path, default=ROOT / 'experiments' / 'evidencias')
    p.add_argument('--modes', nargs='+', choices=list(MODES), default=list(MODES)[:4])
    p.add_argument('--cases', type=Path, default=ROOT / 'experiments' / 'cases.json')
    args = p.parse_args()
    agent = build_agent(os.environ.get('FLUXO_INTERNAL_TOKEN', ''))
    cases = json.loads(args.cases.read_text(encoding='utf-8-sig'))
    evaluate(agent, cases, args.modes, args.output)


if __name__ == '__main__':
    main()
