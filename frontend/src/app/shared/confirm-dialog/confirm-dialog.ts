import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ConfirmDialog as PrimeConfirmDialog } from 'primeng/confirmdialog';

@Component({
  selector: 'app-confirm-dialog',
  imports: [PrimeConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p-confirm-dialog defaultFocus="reject" [style]="{ width: \'min(28rem, calc(100vw - 2rem))\' }" />',
})
export class ConfirmDialog {}
