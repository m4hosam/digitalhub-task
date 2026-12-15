import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18n } from '../../core/i18n/i18n';
import { Brand } from '../../shared/brand/brand';
import { LanguageSwitch } from '../../shared/language-switch/language-switch';

@Component({
  selector: 'app-auth-layout',
  imports: [Brand, LanguageSwitch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="auth-layout">
      <section class="auth-panel" aria-labelledby="auth-heading">
        <header class="auth-brand"><app-brand /><app-language-switch /></header>

        <div class="auth-content"><ng-content /></div>

        <footer class="auth-footer"><i class="pi pi-map-marker" aria-hidden="true"></i> {{ i18n.t('officeAddress') }}</footer>
      </section>

      <div class="auth-photo" aria-hidden="true">
        <img src="meeting-room.jpg" alt="" fetchpriority="high" width="1536" height="1024">
      </div>
    </main>
  `,
  styleUrl: './auth-layout.css',
})
export class AuthLayout {
  protected readonly i18n = inject(I18n);
}
