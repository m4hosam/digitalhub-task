import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'primeng/button';
import { Message } from 'primeng/message';
import { ApiError } from '../../core/api/api-error';

@Component({
  selector: 'app-error-message',
  imports: [Button, Message],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-message severity="error" icon="pi pi-exclamation-circle">
      <strong>{{ error().message }}</strong>
      @if (error().details.length) {
        <ul>
          @for (detail of error().details; track detail) {
            <li>{{ detail }}</li>
          }
        </ul>
      }
      @if (retryable()) {
        <div class="retry"><p-button label="Try again" size="small" severity="secondary" (onClick)="retry.emit()" /></div>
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
}
