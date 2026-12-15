import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { DatePicker } from 'primeng/datepicker';
import { clockPattern } from '../office-time';

const arabicIndicDigits = '٠١٢٣٤٥٦٧٨٩';
const persianDigits = '۰۱۲۳۴۵۶۷۸۹';

/** Converts Arabic-Indic and Persian digits typed on Arabic keyboards to 0-9. */
function toLatinDigits(value: string): string {
  return value
    .replace(/[٠-٩]/g, (digit) => String(arabicIndicDigits.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String(persianDigits.indexOf(digit)));
}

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

    const entered = toLatinDigits(input.value.trim());
    // Accept "9:30" as shorthand for "09:30".
    const time = /^\d:/.test(entered) ? entered.padStart(5, '0') : entered;
    const control = this.control();
    control.setValue(time, { emitModelToViewChange: clockPattern.test(time) });
    control.markAsDirty();
    this.edited.emit();
  }
}
