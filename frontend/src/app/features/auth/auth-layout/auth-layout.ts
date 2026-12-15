import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18n } from '../../../core/i18n/i18n';
import { Brand } from '../../../shared/brand/brand';
import { LanguageSwitch } from '../../../shared/language-switch/language-switch';

@Component({
  selector: 'app-auth-layout',
  imports: [Brand, LanguageSwitch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.css',
})
export class AuthLayout {
  protected readonly i18n = inject(I18n);
}
