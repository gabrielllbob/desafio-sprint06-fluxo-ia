"""Rasteriza Mermaid real com pacote npm local e Chromium Playwright."""
from pathlib import Path
import os
import subprocess

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
NAMES = ('arquitetura', 'sequencia', 'der')


def main():
    source = ROOT / '.local' / 'mermaid' / 'node_modules' / 'mermaid' / 'dist' / 'mermaid.esm.min.mjs'
    subprocess.run(['node', 'scripts/render_diagrams.mjs', str(source), *NAMES], cwd=ROOT, check=True)
    media = ROOT / 'docs' / 'assets' / 'diagrams'
    with sync_playwright() as pw:
        browser = pw.chromium.launch(channel=os.getenv('FLUXO_BROWSER') or None,
                                     args=['--allow-file-access-from-files'])
        page = browser.new_page(viewport={'width': 1280, 'height': 1400}, device_scale_factor=2)
        for name in NAMES:
            html = media / f'.{name}.render.html'
            try:
                page.goto(html.as_uri())
                page.wait_for_function("document.body.dataset.done || document.body.dataset.error")
                error = page.locator('body').get_attribute('data-error')
                if error:
                    raise RuntimeError(error)
                page.locator('#diagram').screenshot(path=media / f'{name}.png')
            finally:
                html.unlink(missing_ok=True)
        browser.close()


if __name__ == '__main__':
    main()
