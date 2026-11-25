import {readFile, writeFile} from 'node:fs/promises';
import {pathToFileURL} from 'node:url';
import {resolve} from 'node:path';

const [mermaidPath, ...names] = process.argv.slice(2);
for (const name of names) {
  const dir = 'docs/assets/diagrams';
  const data = await readFile(`${dir}/${name}.mmd`, 'utf8');
  const source = JSON.stringify(data).replace(/</g, '\\u003c');
  const module = pathToFileURL(resolve(mermaidPath)).href;
  const html = `<!doctype html><meta charset="utf-8"><style>body{margin:0;background:white}#diagram{display:inline-block;padding:20px}svg{height:auto;max-width:1100px}</style><div id="diagram"></div><script type="module">import mermaid from ${JSON.stringify(module)}; mermaid.initialize({startOnLoad:false,securityLevel:'strict',theme:'base',themeVariables:{fontFamily:'Segoe UI',primaryColor:'#e7f3ef',primaryTextColor:'#132a35',primaryBorderColor:'#146256',lineColor:'#45606b',secondaryColor:'#f3f6f5'}}); try { const {svg}=await mermaid.render('figure',${source});document.getElementById('diagram').replaceChildren(new DOMParser().parseFromString(svg,'image/svg+xml').documentElement);document.body.dataset.done='yes'; } catch(e) {document.body.dataset.error=String(e)}</script>`;
  await writeFile(`${dir}/.${name}.render.html`, html);
}
