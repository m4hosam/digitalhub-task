import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { Button } from 'primeng/button';
import { Message } from 'primeng/message';
import { ApiError } from '../../core/api/api-error';
import { I18n } from '../../core/i18n/i18n';

@Component({
  selector: 'app-error-message',
  imports: [Button, Message],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-message severity="error" icon="pi pi-exclamation-circle">
      <strong><bdi>{{ summary() }}</bdi></strong>
      @if (details().length) {
        <ul>
          @for (detail of details(); track detail) {
            <li><bdi>{{ detail }}</bdi></li>
          }
        </ul>
      }
      @if (retryable()) {
        <div class="retry">
          <p-button [label]="i18n.t('tryAgain')" size="small" severity="secondary" (onClick)="retry.emit()" />
        </div>
      }
    </p-message>
  `,
  styles: `
    :host { display: block; }
    ul { margin: 0.35rem 0 0; padding-inline-start: 1.2rem; }
    .retry { margin-top: 0.7rem; }
  `,
})
export class ErrorMessage {
  readonly error = input.required<ApiError>();
  readonly retryable = input(false);
  readonly retry = output<void>();

  protected readonly i18n = inject(I18n);
  protected readonly summary = computed(() => this.error().messageFor(this.i18n.language()));
  protected readonly details = computed(() => this.error().detailsFor(this.i18n.language()));
}
