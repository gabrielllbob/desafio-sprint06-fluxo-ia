import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type IconName =
  | 'alert'
  | 'book'
  | 'check'
  | 'chevron'
  | 'clock'
  | 'cloud-off'
  | 'cpu'
  | 'file'
  | 'filter'
  | 'lock'
  | 'logout'
  | 'question'
  | 'refresh'
  | 'route'
  | 'search'
  | 'send'
  | 'shield'
  | 'spark'
  | 'wifi-off'
  | 'x';

/** Ícones SVG embutidos (sem dependência ou arquivo externo). Sempre decorativos. */
@Component({
  selector: 'app-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'icon', 'aria-hidden': 'true' },
  template: `
    <svg viewBox="0 0 24 24" width="1em" height="1em" fill="none" stroke="currentColor" stroke-width="2"
      stroke-linecap="round" stroke-linejoin="round" focusable="false">
      @switch (name()) {
        @case ('alert') { <path d="M12 3 2 20h20L12 3Z" /><path d="M12 10v4" /><path d="M12 17h.01" /> }
        @case ('book') { <path d="M4 5a2 2 0 0 1 2-2h13v16H6a2 2 0 0 0-2 2V5Z" /><path d="M19 19v2H6" /><path d="M8 7h7" /> }
        @case ('check') { <circle cx="12" cy="12" r="9" /><path d="m8 12 3 3 5-6" /> }
        @case ('chevron') { <path d="m9 6 6 6-6 6" /> }
        @case ('clock') { <circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /> }
        @case ('cloud-off') { <path d="M7 18h10a4 4 0 0 0 1-7.9A6 6 0 0 0 7.2 8.3 4.5 4.5 0 0 0 7 18Z" /><path d="m3 3 18 18" /> }
        @case ('cpu') { <rect x="6" y="6" width="12" height="12" rx="2" /><path d="M9 2v4M15 2v4M9 18v4M15 18v4M2 9h4M2 15h4M18 9h4M18 15h4" /> }
        @case ('file') { <path d="M14 3H6a1 1 0 0 0-1 1v16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V8l-5-5Z" /><path d="M14 3v5h5" /><path d="M9 13h6M9 17h4" /> }
        @case ('filter') { <path d="M3 5h18l-7 8v6l-4 2v-8L3 5Z" /> }
        @case ('lock') { <rect x="4" y="10" width="16" height="11" rx="2" /><path d="M8 10V7a4 4 0 0 1 8 0v3" /> }
        @case ('logout') { <path d="M15 4h3a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-3" /><path d="m10 16-4-4 4-4" /><path d="M6 12h10" /> }
        @case ('question') { <circle cx="12" cy="12" r="9" /><path d="M9.5 9a2.5 2.5 0 0 1 4.9.8c0 1.7-2.4 2.2-2.4 3.7" /><path d="M12 17h.01" /> }
        @case ('refresh') { <path d="M20 12a8 8 0 1 1-2.3-5.7" /><path d="M20 4v5h-5" /> }
        @case ('route') { <circle cx="6" cy="18" r="2.5" /><circle cx="18" cy="6" r="2.5" /><path d="M8.5 18H16a3 3 0 0 0 0-6H8a3 3 0 0 1 0-6h7.5" /> }
        @case ('search') { <circle cx="11" cy="11" r="7" /><path d="m20 20-3.5-3.5" /> }
        @case ('send') { <path d="M4 12 20 4l-6 16-3-7-7-1Z" /><path d="m11 13 9-9" /> }
        @case ('shield') { <path d="M12 3 4 6v6c0 5 3.5 8 8 9 4.5-1 8-4 8-9V6l-8-3Z" /><path d="m9 9 6 6M15 9l-6 6" /> }
        @case ('spark') { <path d="M12 3v4M12 17v4M3 12h4M17 12h4" /><path d="m12 8 1.5 2.5L16 12l-2.5 1.5L12 16l-1.5-2.5L8 12l2.5-1.5L12 8Z" /> }
        @case ('wifi-off') { <path d="M2 8.8a15 15 0 0 1 4.2-2.6M10 5.1A15 15 0 0 1 22 8.8" /><path d="M5 12.6a10 10 0 0 1 5.2-2.5M17 11a10 10 0 0 1 2 1.6" /><path d="M8.5 16.2a5 5 0 0 1 7 0" /><path d="M12 20h.01" /><path d="m3 3 18 18" /> }
        @case ('x') { <path d="M6 6l12 12M18 6 6 18" /> }
      }
    </svg>
  `,
  styles: `
    :host { display: inline-flex; flex: none; line-height: 0; }
    svg { width: 1.15em; height: 1.15em; }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();
}
