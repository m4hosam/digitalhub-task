import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { DatePicker } from 'primeng/datepicker';
import { clockPattern } from '../office-time';

@Component({
  selector: 'app-booking-time-picker',
  imports: [ReactiveFormsModule, DatePicker],
  templateUrl: './booking-time-picker.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingTimePicker {
  readonly inputId = input.required<string>();
  readonly control = input.required<FormControl<string>>();
  readonly pickerLabel = input.required<string>();
  readonly errorId = input<string | null>(null);
  readonly edited = output<void>();
  readonly opened = output<void>();
  readonly closed = output<void>();

  protected enterTime(event: Event): void {
    const input = event.target;
    if (!(input instanceof HTMLInputElement)) {
      return;
    }

    const entered = input.value.trim()
      .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
      .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)));
    const time = /^\d:/.test(entered) ? entered.padStart(5, '0') : entered;
    const control = this.control();
    control.setValue(time, { emitModelToViewChange: clockPattern.test(time) });
    control.markAsDirty();
    this.edited.emit();
  }
}
