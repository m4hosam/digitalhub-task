import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18n } from '../../core/i18n/i18n';

@Component({
  selector: 'app-brand',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="brand-mark"><i class="pi pi-th-large" aria-hidden="true"></i></span>
    <span class="brand-name"><bdi>Digital<span>Hub</span></bdi><small>{{ i18n.t('brandSubtitle') }}</small></span>
  `,
  styles: `
    :host { display: inline-flex; align-items: center; gap: 0.7rem; }
    .brand-mark {
      display: grid;
      place-items: center;
      flex: 0 0 2.4rem;
      aspect-ratio: 1;
      border-radius: 0.68rem;
      background: var(--green);
      color: white;
    }
    .brand-mark i { font-size: 1.07rem; }
    .brand-name { font-weight: 800; font-size: 1.1rem; letter-spacing: -0.055em; line-height: 1.1; color: var(--ink); }
    .brand-name bdi > span { color: var(--green); }
    small { display: block; font-size: 0.55rem; font-weight: 800; letter-spacing: 0.12em; margin-top: 0.23rem; color: var(--muted); text-transform: uppercase; }
    small:lang(ar) { font-size: 0.65rem; letter-spacing: normal; line-height: 1.35; }
  `,
})
export class Brand {
  protected readonly i18n = inject(I18n);
}
