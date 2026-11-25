# Design system — Fluxo IA

Paleta: azul-marinho `#132A35` (19,42,53) para navegação/títulos; verde-petróleo `#146256` (20,98,86) para ação; acento menta `#D8F2E9` (216,242,233) com texto `#155346` (21,83,70); fundo `#F3F6F5` (243,246,245), superfície `#FFFFFF` (255,255,255); texto secundário `#45606B` (69,96,107); sucesso `#185B40` (24,91,64); alerta `#805310` (128,83,16); erro `#A02736` (160,39,54). Contraste textual alvo WCAG AA 4,5:1. Não codificar status apenas com cor.

Tipografia: Segoe UI/sistema offline, display 38/700, h1 30/700, h2 23/700, h3 17/700, h4 15/650, corpo 15/400, legenda 13/500. Escala de espaço em px: 4, 8, 12, 16, 24, 32, 48. Foco visível, efeitos curtos e respeito a `prefers-reduced-motion`.

**Desktop:** cabeçalho marinho com identidade e estado; título da estação de trabalho; chat como coluna principal (sugestões, resposta, fontes, entrada) e catálogo ao lado (busca + cards). Detalhes por diálogo, com retorno ao elemento de origem.

**Mobile:** cabeçalho compacto, chat acima do catálogo; diálogo com largura fluida. Nenhuma função depende de hover. Status de rede em região de anúncio e tratamento de espera, erro com retomada, resultado vazio e sucesso. Acesso inicial simples por passe local; não é autenticação corporativa.

Componentes: badge de ambiente, formulário de acesso, botões de sugestão, painel de resposta com fontes expansíveis, skeleton, catálogo e filtros, diálogo com seções e avisos. Explore o sistema somente com dados sintéticos.
