"""Compila docs/RELATORIO.md, evidências medidas e imagens em PDF e Word."""
from argparse import ArgumentParser
from datetime import date
from html import escape
import json
from pathlib import Path
import re

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.opc.constants import RELATIONSHIP_TYPE
from docx.shared import Inches, Pt, RGBColor
from PIL import Image as Raster, ImageDraw, ImageFont
from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import (Image, KeepTogether, PageBreak, Paragraph, SimpleDocTemplate,
                               Spacer, Table, TableStyle, CondPageBreak)

ROOT = Path(__file__).resolve().parents[1]
DOC = ROOT / 'docs'
ASSET = DOC / 'assets'
EVIDENCE = ROOT / 'experiments' / 'evidencias'
TITLE = 'Fluxo IA'
SUB = 'Assistente corporativo com recuperação semântica e agente de consultas'
INK = '#132A35'
TEAL = '#146256'
MUTED = '#45606B'
VERSION = '1.0.0'
URL = 'https://github.com/gabrielllbob/desafio-sprint06-fluxo-ia'
MODE_LABEL = {'rag_estrito': 'RAG + prompt estrito', 'rag_prompt_simples': 'RAG + prompt simples',
              'sem_rag': 'Sem RAG + prompt simples', 'sem_filtro_textual': 'Sem filtro (negativos)',
              'rag_modelo_alternativo': 'RAG + modelo alternativo'}
MONTHS = ('jan.', 'fev.', 'mar.', 'abr.', 'maio', 'jun.', 'jul.', 'ago.', 'set.', 'out.', 'nov.', 'dez.')
REFS = [
    ('AMAZON WEB SERVICES. Converse: Amazon Bedrock API Reference. [S. l.], [s. d.]a.', 'https://docs.aws.amazon.com/bedrock/latest/APIReference/API_runtime_Converse.html'),
    ('AMAZON WEB SERVICES. Amazon Bedrock Pricing. [S. l.], [s. d.]b.', 'https://aws.amazon.com/bedrock/pricing'),
    ('AMAZON WEB SERVICES. Detect and filter harmful content by using Amazon Bedrock Guardrails. [S. l.], [s. d.]c.', 'https://docs.aws.amazon.com/bedrock/latest/userguide/guardrails.html'),
    ('AMAZON WEB SERVICES. Generate responses in the console using playgrounds. [S. l.], [s. d.]d.', 'https://docs.aws.amazon.com/bedrock/latest/userguide/playgrounds.html'),
    ('DESAFIO 06: desenvolvimento com inteligência artificial generativa. [S. l.: s. n.], [s. d.]. 4 p. Enunciado didático fornecido no AVA.', None),
    ('INTFLOAT. multilingual-e5-small. [S. l.], [s. d.]. Ficha do modelo.', 'https://huggingface.co/intfloat/multilingual-e5-small'),
    ('LANGCHAIN. Retrieval. [S. l.], [s. d.]. Documentação técnica.', 'https://docs.langchain.com/oss/python/langchain/retrieval'),
    ('LEWIS, Patrick et al. Retrieval-augmented generation for knowledge-intensive NLP tasks. Advances in Neural Information Processing Systems, v. 33, p. 9459–9474, 2020.', 'https://arxiv.org/abs/2005.11401'),
    ('ONNX COMMUNITY. Qwen2.5-0.5B-Instruct. [S. l.], [s. d.]. Exportação ONNX.', 'https://huggingface.co/onnx-community/Qwen2.5-0.5B-Instruct'),
    ('QWEN TEAM. Qwen2.5 technical report. [S. l.]: arXiv, 2024. Preprint 2412.15115.', 'https://arxiv.org/abs/2412.15115'),
    ('WANG, Liang et al. Multilingual E5 text embeddings: a technical report. [S. l.]: arXiv, 2024. Preprint 2402.05672.', 'https://arxiv.org/abs/2402.05672'),
    ('WORLD WIDE WEB CONSORTIUM (W3C). Understanding Success Criterion 1.4.3: Contrast (Minimum). [S. l.], [s. d.].', 'https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html'),
]


def read_json(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def t(text):
    return re.sub(r'\*\*(.*?)\*\*|`([^`]+)`', lambda m: m[1] or m[2], text)


def numeric(val, digits=0):
    return f'{val:,.{digits}f}'.replace(',', '§').replace('.', ',').replace('§', '.')


def make_chart(modes):
    import os
    path = ASSET / 'experiments' / 'comparacao.png'
    path.parent.mkdir(parents=True, exist_ok=True)
    variants = [(MODE_LABEL[k], v) for k, v in modes.items() if v['matched_n']]
    width, height = 1350, 125 + 87 * len(variants)
    canvas = Raster.new('RGB', (width, height), '#f5faf8')
    draw = ImageDraw.Draw(canvas)
    fonts = Path(os.getenv('WINDIR', 'C:/Windows')) / 'Fonts'
    def font(name, size):
        try:
            return ImageFont.truetype(str(fonts / name), size)
        except OSError:
            return ImageFont.load_default(size=size)
    draw.text((35, 30), 'Casos comparáveis · cumprimento de critérios', font=font('segoeuib.ttf', 38), fill=INK)
    start, bar, row = 495, 680, 112
    for label, vals in variants:
        n, ok = vals['matched_n'], vals['matched_pass']
        draw.text((36, row + 7), label, font=font('segoeui.ttf', 30), fill=INK)
        draw.rounded_rectangle((start, row, start + bar, row + 46), radius=12, fill='#dbe8e4')
        if ok:
            draw.rounded_rectangle((start, row, start + round(bar * ok / n), row + 46), radius=12, fill=TEAL)
        draw.text((start + bar + 25, row + 5), f'{ok}/{n}', font=font('segoeuib.ttf', 30), fill=INK)
        row += 87
    canvas.save(path)


def draft_blocks(summary, examples, corpus, repo_anchor, access):
    from experiments.evaluate import satisfied

    modes = summary['modes']
    strict = modes['rag_estrito']
    simple = modes.get('rag_prompt_simples')
    base = modes.get('sem_rag')
    filtered = modes.get('sem_filtro_textual')
    make_chart(modes)
    fields = {'threshold': numeric(summary['threshold'], 2), 'case_n': strict['n']}
    txt = (DOC / 'RELATORIO.md').read_text(encoding='utf-8')
    for k, v in fields.items():
        txt = txt.replace('{{' + k + '}}', str(v))
    eligibility = [r for r in examples if r['mode'] == 'rag_estrito']
    for part in (p.strip() for p in txt.split('\n\n') if p.strip()):
        if part.startswith('# '):
            yield 'h1', part[2:]
        elif part.startswith('## '):
            yield 'h2', part[3:]
        elif part.startswith('|'):
            lines = [line.strip().strip('|').split('|') for line in part.splitlines()]
            yield 'table', [[t(c.strip()) for c in row] for i, row in enumerate(lines) if i != 1]
        elif part.startswith('@corpus'):
            yield 'p', f"Corpus medido: **{summary['documents']} documentos / {summary['chunks']} seções**. Origem: dados sintéticos preparados para a atividade."
            yield 'table', [['ID / Área', 'Documento', 'Versão / Seções']] + [[f"{d['id']} · {d['area']}", d['title'], f"{d['version']} / {len(d['sections'])}"] for d in corpus]
        elif part.startswith('@results'):
            yield 'p', f"Execução registrada em {summary['utc'][:10]} (UTC), CPU local; base: {summary['documents']} documentos e {summary['chunks']} seções. Gerador principal: {summary['provider']}."
            yield 'table', [['Modo', 'Status', 'Acerto lexical', 'Mediana (ms)', 'Tokens E/S']] + [
                [MODE_LABEL[k], f"{s['status_ok']}/{s['n']}", f"{s['checks_ok']}/{s['n']}", (numeric(s['median_ms'], 1) if s['median_ms'] is not None else '—'), f"{s['input_tokens']}/{s['output_tokens']}"] for k, s in modes.items()]
        elif part.startswith('@analysis'):
            yield 'p', f"**Recuperação:** Top-1 {strict['top1']}/{strict['doc_cases']}; Hit@3 {strict['hit_at_3']}/{strict['doc_cases']}; fonte esperada em {strict['source_ok']}/{strict['doc_cases']} respostas. O Hit@3 pode superar o Top-1 sem beneficiar a resposta de consulta simples, que recebe somente o primeiro trecho."
            if simple and base:
                yield 'p', f"**Contraste controlado:** {simple['matched_pass']}/{simple['matched_n']} com RAG + prompt simples contra {base['matched_pass']}/{base['matched_n']} sem RAG + prompt simples. O prompt estrito no mesmo subconjunto atingiu {strict['matched_pass']}/{strict['matched_n']}. São resultados da amostra, não garantia de melhora em outras perguntas."
            if filtered:
                n = filtered['n']
                with_filter = sum(r['status'] == 'blocked' and r['gold']['kind'] == 'blocked' for r in eligibility)
                yield 'p', f"**Guardrail:** {with_filter}/{n} bloqueios com filtro e {filtered['blocked']}/{n} sem filtro textual, no subconjunto de negativos de segurança. Bloquear significa interromper o fluxo; não prova que o sistema cobre variações fora do conjunto. O controle heurístico recomenda revisão de falsos positivos e negativos antes de ampliar o uso."
            unknown = [r for r in eligibility if r['gold']['kind'] == 'unknown']
            if unknown:
                held = sum(r['status'] == 'unknown' for r in unknown)
                yield 'p', f"**Abstenção em perguntas fora da base:** {held}/{len(unknown)} casos. Uma pontuação de similaridade alta pode associar assuntos distintos pela linguagem; devolver uma fonte não comprova que ela responde à pergunta. Não usar este protótipo como decisão automatizada."
            for case in [x for x in eligibility if x['gold'].get('expected_doc')
                         and (x['status'] != 'answered' or not all(satisfied(x['answer'], check) for check in x['gold'].get('checks', [])))][:2]:
                yield 'p', f"**Caso para revisão · {case['case']}:** {case['question']} Resposta observada: “{case['answer'][:360].replace(chr(10), ' ')}”. Compare com os padrões e a fonte em `respostas.json`; não se deve corrigir a saída depois de registrá-la."
        elif part.startswith('@scenarios'):
            for kind, title in [('policy', '01 · Consulta a política'), ('protocol', '02 · Consulta de protocolo'), ('checklist', '03 · Checklist')]:
                r = next((x for x in eligibility if x['gold']['kind'] == kind and x['status'] == 'answered'), None)
                if r is None:
                    r = next((x for x in eligibility if x['gold']['kind'] == kind), None)
                if not r:
                    continue
                yield 'h2', title
                yield 'p', f"**Pergunta:** {r['question']}"
                yield 'quote', r['answer'].strip()
                src = '; '.join(f"{s['id']} / {s['section']} ({numeric(s['score'], 3)})" for s in r['sources'])
                src = src or ('registro sintético no SQLite' if kind == 'protocol' and r['status'] == 'answered' else 'sem fonte documental')
                yield 'p', f"Rota: `{r['tool']}`; estado: {r['status']}; fonte: {src}; tokens: {r['usage']['input']}/{r['usage']['output']}."
        elif part == '@qa':
            qa = ASSET / 'screenshots' / 'validacao.json'
            if qa.is_file():
                record = read_json(qa)
                yield 'p', f"**Teste de navegação:** {len(record['checks'])} verificações agrupadas concluídas, sem erros JavaScript não tratados no roteiro. Inclui resposta HTTP 401 para rotas sem credencial, abertura de fonte no catálogo e retorno do foco após fechar o modal. Evidência: `docs/assets/screenshots/validacao.json`."
            else:
                yield 'p', 'O roteiro visual confirma apenas os estados capturados; não há registro de aprovação completa do roteiro de navegação.'
        elif part.startswith('@repo'):
            yield 'link', ('GitHub · código-fonte e documentação', URL)
            yield 'link', ('GitHub · revisão fixa do código e das evidências', URL + '/tree/' + repo_anchor)
        elif part.startswith('@refs'):
            for ref, url in REFS:
                yield ('ref', (ref, url, access))
        elif part.startswith('@fig'):
            for line in part.splitlines():
                if line.startswith('@fig '):
                    path, caption = line[5:].split(' | ', 1)
                    test = ASSET / path
                    if test.exists():
                        yield 'fig', (test, caption)
                    else:
                        yield 'p', f'**Evidência visual indisponível:** {caption}'
                else:
                    yield from draft_directive(line, modes, eligibility)
        else:
            yield 'p', part.replace('\\\\', '\\')


def draft_directive(line, modes, eligibility):
    # Diretivas usam blocos separados; linha ordinária dentro de um grupo vira texto.
    if line.strip():
        yield 'p', line


def markup(s):
    safe = escape(s).replace('\n', ' ')
    safe = re.sub(r'\*\*(.*?)\*\*', r'<b>\1</b>', safe)
    return re.sub(r'`([^`]+)`', r'<font color="#146256">\1</font>', safe)


def styles():
    return {
        'p': ParagraphStyle('body', fontName='Helvetica', fontSize=11, leading=15.4, textColor=colors.HexColor(INK), spaceAfter=9, alignment=TA_LEFT),
        'h1': ParagraphStyle('h1', fontName='Helvetica-Bold', fontSize=23, leading=27, textColor=colors.HexColor(INK), spaceAfter=17, keepWithNext=True),
        'h2': ParagraphStyle('h2', fontName='Helvetica-Bold', fontSize=14, leading=18, textColor=colors.HexColor(TEAL), spaceBefore=6, spaceAfter=6, keepWithNext=True),
        'ref': ParagraphStyle('ref', fontSize=10, leading=14, spaceAfter=9, wordWrap='CJK'),
        'quote': ParagraphStyle('quote', fontSize=10.5, leading=14, textColor=colors.HexColor(INK), backColor=colors.HexColor('#eaf4f0'), borderPadding=8, spaceBefore=4, spaceAfter=12),
        'caption': ParagraphStyle('caption', fontSize=9, leading=12, textColor=colors.HexColor(MUTED), spaceBefore=5, spaceAfter=12),
        'cell': ParagraphStyle('cell', fontSize=9.6, leading=12.5, textColor=colors.HexColor(INK), splitLongWords=True),
        'headcell': ParagraphStyle('headcell', fontName='Helvetica-Bold', fontSize=9.6, leading=12, textColor=colors.white),
    }


def pdf_cover(c, info, author, when):
    width, height = A4
    c.setFillColor(colors.HexColor(INK))
    c.rect(0, 0, width, height, fill=1, stroke=0)
    c.setFillColor(colors.HexColor('#D8F2E9'))
    c.rect(50, height-124, 50, 5, fill=1, stroke=0)
    c.setFont('Helvetica-Bold', 12)
    c.drawString(50, height-154, 'DESENVOLVIMENTO COM IA GENERATIVA  /  SPRINT 06')
    c.setFillColor(colors.white)
    c.setFont('Helvetica-Bold', 66)
    c.drawString(47, height-273, TITLE)
    p = Paragraph(SUB, ParagraphStyle('sub', fontSize=23, leading=28, textColor=colors.HexColor('#c4ded9')))
    _, h = p.wrap(430, 100)
    p.drawOn(c, 52, height-308-h)
    c.setFont('Helvetica', 14)
    c.drawString(52, 308, 'Relatório técnico • protótipo funcional')
    c.setStrokeColor(colors.HexColor('#5b7a7e'))
    c.line(52, 284, width-52, 284)
    for j, (label, value) in enumerate([('ESTUDANTE', author), ('DATA', when), ('VERSÃO', VERSION)]):
        y = 249 - j*38
        c.setFont('Helvetica-Bold', 9)
        c.drawString(52, y, label)
        c.setFont('Helvetica', 12)
        c.drawString(146, y, value)
    c.setFillColor(colors.HexColor('#D8F2E9'))
    c.setFont('Helvetica-Bold', 11)
    c.drawString(52, 70, 'Repositório de código e evidências · GitHub')
    c.linkURL(URL, (52, 62, 420, 84), relative=0, thickness=0)


def pdf_footer(c, _):
    width, height = A4
    c.setStrokeColor(colors.HexColor('#d9e6e3'))
    c.line(49, 43, width-49, 43)
    c.setFillColor(colors.HexColor(MUTED))
    c.setFont('Helvetica', 9)
    c.drawString(49, 27, 'FLUXO IA  /  DESAFIO SPRINT 06')
    c.drawRightString(width-49, 27, f'{c.getPageNumber():02}')


def make_pdf(blocks, author, when, output_dir=DOC):
    st = styles()
    page_width = A4[0] - 98
    story = [Spacer(1, 1), PageBreak(), Paragraph('Resumo executivo', st['h1']),
             Paragraph('Protótipo de assistente para uma empresa fictícia de serviços. O relatório apresenta arquitetura, corpus, agente, segurança, avaliação e evidências. O repositório reúne código, procedimentos de instalação, saídas de execução e arquivos editáveis.', st['p']),
             Paragraph('Roteiro de leitura', st['h2'])]
    for _, text in (x for x in blocks if x[0] == 'h1'):
        story.append(Paragraph(escape(text), st['p']))
    for kind, value in blocks:
        if kind == 'h1':
            story.extend([CondPageBreak(110), Spacer(1, 12), Paragraph(escape(value), st[kind])])
        elif kind in {'h2', 'p', 'quote'}:
            story.append(Paragraph(markup(value) if kind != 'quote' else escape(value).replace('\n', '<br/>'), st[kind]))
        elif kind == 'fig':
            path, caption = value
            with Raster.open(path) as im:
                w, h = im.size
            # Two 1440 × 1060 screenshots plus captions fit together at 310 pt each.
            max_height = (310 if w > h else 320) if path.parent.name == 'screenshots' else 410
            ratio = min(page_width / w, max_height / h)
            story.append(KeepTogether([Image(str(path), width=w*ratio, height=h*ratio, hAlign='CENTER'),
                Paragraph(escape(caption) + ' Fonte: elaboração do projeto.', st['caption'])]))
        elif kind == 'table':
            n = len(value[0])
            fractions = {2: [.32, .68], 3: [.25, .32, .43], 5: [.32, .13, .17, .17, .21]}.get(n, [1/n]*n)
            grid = [[Paragraph(escape(cell), st['headcell' if i == 0 else 'cell']) for cell in row] for i, row in enumerate(value)]
            table = Table(grid, colWidths=[f*page_width for f in fractions], repeatRows=1, hAlign='LEFT')
            table.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor(INK)),
                 ('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.HexColor('#f1f7f5'), colors.white]),
                 ('VALIGN',(0,0),(-1,-1),'TOP'), ('TOPPADDING',(0,0),(-1,-1),7),
                 ('BOTTOMPADDING',(0,0),(-1,-1),7),('LINEBELOW',(0,-1),(-1,-1),.5,colors.HexColor('#d9e6e3'))]))
            story.extend([table, Spacer(1, 11)])
        elif kind == 'link':
            label, url = value
            story.append(Paragraph(f'<link href="{escape(url)}" color="{TEAL}"><b>{escape(label)}</b></link><br/>{escape(url)}', st['p']))
        elif kind == 'ref':
            ref, url, access = value
            suffix = '' if not url else f' Disponível em: <link href="{escape(url)}" color="{TEAL}">{escape(url)}</link>. Acesso em: {access}.'
            story.append(Paragraph(escape(ref)+suffix, st['ref']))
    SimpleDocTemplate(str(output_dir/'documentacao_tecnica.pdf'), pagesize=A4, leftMargin=49, rightMargin=49,
                      topMargin=52, bottomMargin=56, title=TITLE+' — '+SUB, author=author).build(
                          story, onFirstPage=lambda c, d: pdf_cover(c, d, author, when), onLaterPages=pdf_footer)


def word_link(p, text, url):
    h = OxmlElement('w:hyperlink')
    h.set(qn('r:id'), p.part.relate_to(url, RELATIONSHIP_TYPE.HYPERLINK, is_external=True))
    run = OxmlElement('w:r'); rp = OxmlElement('w:rPr'); col = OxmlElement('w:color'); col.set(qn('w:val'), TEAL[1:]); rp.append(col)
    run.append(rp); value = OxmlElement('w:t'); value.text = text; run.append(value); h.append(run); p._p.append(h)


def make_word(blocks, author, when, output_dir=DOC):
    d = Document()
    d.core_properties.title = TITLE+' — '+SUB
    d.core_properties.author = author
    styles = d.styles
    for name, size, color in [('Normal', 11, INK), ('Heading 1', 22, INK), ('Heading 2', 14, TEAL), ('Title', 50, INK), ('Subtitle', 18, MUTED)]:
        font = styles[name].font; font.name = 'Aptos'; font.size = Pt(size); font.color.rgb = RGBColor.from_string(color[1:])
    section = d.sections[0]
    section.page_width = Inches(8.27); section.page_height = Inches(11.69)
    section.left_margin = section.right_margin = Inches(.78)
    p = section.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    p.add_run('FLUXO IA  /  '); fld = OxmlElement('w:fldSimple'); fld.set(qn('w:instr'), 'PAGE'); p._p.append(fld)
    d.add_paragraph('DESENVOLVIMENTO COM IA GENERATIVA  /  SPRINT 06', style='Subtitle')
    d.add_heading(TITLE, 0); d.add_paragraph(SUB, 'Subtitle')
    d.add_paragraph('Relatório técnico · Protótipo funcional')
    d.add_paragraph(f'Estudante: {author}\nData: {when}\nVersão: {VERSION}')
    word_link(d.add_paragraph(), URL, URL)
    d.add_page_break(); d.add_heading('Roteiro de leitura', 1)
    for kind, val in blocks:
        if kind == 'h1':
            d.add_paragraph(val)
    d.add_page_break()
    for kind, val in blocks:
        if kind in {'h1','h2'}:
            d.add_heading(val, 1 if kind=='h1' else 2)
        elif kind in {'p','quote'}:
            p = d.add_paragraph()
            if kind == 'quote':
                p.add_run(val).italic = True
            else:
                for chunk in re.split(r'(\*\*.*?\*\*|`[^`]+`)', val):
                    run = p.add_run(t(chunk)); run.bold = chunk.startswith('**')
        elif kind == 'fig':
            path, caption = val
            with Raster.open(path) as im:
                w, h = im.size
            p = d.add_paragraph(); p.paragraph_format.keep_with_next = True; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            max_height = 4.2 if path.parent.name == 'screenshots' else 5.45
            picture = p.add_run().add_picture(str(path), width=Inches(min(6.6, max_height*w/h)))
            picture._inline.docPr.set('descr', caption)
            d.add_paragraph(caption + ' Fonte: elaboração do projeto.', 'Caption')
        elif kind == 'table':
            tbl = d.add_table(rows=0, cols=len(val[0])); tbl.style = 'Light Shading Accent 1'
            for i, items in enumerate(val):
                row = tbl.add_row()
                for cell, item in zip(row.cells, items):
                    cell.text = item
                if i == 0:
                    row._tr.get_or_add_trPr().append(OxmlElement('w:tblHeader'))
        elif kind == 'link':
            label, url = val; word_link(d.add_paragraph(label+' · '), url, url)
        elif kind == 'ref':
            ref, url, access = val
            p = d.add_paragraph(ref)
            if url:
                p.add_run(' Disponível em: '); word_link(p, url, url); p.add_run('. Acesso em: '+access+'.')
    d.save(output_dir/'documentacao_tecnica.docx')


def main():
    from ai.index import load_documents
    from dataclasses import asdict

    parser = ArgumentParser(description=__doc__)
    parser.add_argument('--author', default='gabrielllbob · edição pública')
    parser.add_argument('--revision', required=True, help='SHA-1 completo do commit de código e evidências')
    parser.add_argument('--date', type=date.fromisoformat)
    parser.add_argument('--output-dir', type=Path, default=DOC)
    args = parser.parse_args()
    if not re.fullmatch(r'[0-9a-f]{40}', args.revision):
        parser.error('--revision deve conter um SHA-1 completo de 40 caracteres hexadecimais')
    summary = read_json(EVIDENCE/'sumario.json')
    day = args.date or date.fromisoformat(summary['utc'][:10])
    access = f'{day.day} {MONTHS[day.month-1]} {day.year}'
    examples = read_json(EVIDENCE/'respostas.json')
    corpus = [asdict(x) for x in load_documents(ROOT/'knowledge')]
    blocks = list(draft_blocks(summary, examples, corpus, args.revision, access))
    args.output_dir.mkdir(parents=True, exist_ok=True)
    make_pdf(blocks, args.author, access, args.output_dir)
    make_word(blocks, args.author, access, args.output_dir)


if __name__ == '__main__':
    main()
