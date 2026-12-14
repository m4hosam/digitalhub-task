import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ProgressSpinner } from 'primeng/progressspinner';

@Component({
  selector: 'app-loading',
  imports: [ProgressSpinner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="loading" role="status">
      <p-progress-spinner aria-hidden="true" [style]="{ width: '30px', height: '30px' }" strokeWidth="4" />
      <span>{{ label() }}</span>
    </div>
  `,
  styles: `
    .loading {
      display: grid;
      place-items: center;
      gap: 0.75rem;
      min-height: 12rem;
      color: var(--muted);
      text-align: center;
    }
  `,
})
export class Loading {
  readonly label = input.required<string>();
}
