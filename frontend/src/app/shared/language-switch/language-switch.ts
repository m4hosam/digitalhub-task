import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18n } from '../../core/i18n/i18n';

@Component({
  selector: 'app-language-switch',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="languages" role="group" [attr.aria-label]="i18n.t('language')">
      <button type="button" lang="en" [attr.aria-pressed]="i18n.language() === 'en'"
        (click)="i18n.setLanguage('en')">English</button>
      <button type="button" lang="ar" [attr.aria-pressed]="i18n.language() === 'ar'"
        (click)="i18n.setLanguage('ar')">العربية</button>
    </div>
  `,
  styles: `
    .languages {
      display: inline-flex;
      align-items: center;
      gap: 0.1rem;
      padding: 0.16rem;
      border: 1px solid var(--line);
      border-radius: 0.58rem;
    }
    button {
      min-height: 1.9rem;
      padding-inline: 0.4rem;
      border: 0;
      border-radius: 0.4rem;
      background: transparent;
      color: var(--muted);
      font-size: 0.72rem;
      font-weight: 750;
      cursor: pointer;
    }
    button[aria-pressed='true'], button:hover { color: var(--green); background: var(--mist); }
  `,
})
export class LanguageSwitch {
  protected readonly i18n = inject(I18n);
}
