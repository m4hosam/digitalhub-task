import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AutoFocus } from 'primeng/autofocus';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { finalize } from 'rxjs';
import { ApiError, asApiError } from '../../../core/api/api-error';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { Room } from '../../rooms/room.model';
import { Booking } from '../booking.model';
import { BookingsService } from '../bookings.service';
import {
  bookingInstant, BookingTimeError, BookingTimes, formatDay, initialBookingTimes, validateBookingTime,
} from '../office-time';

const timeFields = [
  { name: 'start', label: 'startTime', pickerLabel: 'chooseStartTime', required: 'startTimeRequired' },
  { name: 'end', label: 'endTime', pickerLabel: 'chooseEndTime', required: 'endTimeRequired' },
] as const;
type TimeField = typeof timeFields[number]['name'];
const clockPattern = /^(?:[01]\d|2[0-3]):[0-5]\d$/;
const timeValidators = [Validators.required, Validators.pattern(clockPattern)];

@Component({
  selector: 'app-booking-form',
  imports: [ReactiveFormsModule, AutoFocus, Button, DatePicker, Dialog, InputText, ErrorMessage],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingForm implements OnInit {
  private readonly builder = inject(FormBuilder).nonNullable;
  private readonly bookings = inject(BookingsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly room = input.required<Room>();
  readonly date = input.required<string>();
  readonly bookedBy = input.required<string>();
  readonly initialTimes = input<BookingTimes>();
  readonly created = output<Booking>();
  readonly closed = output<void>();
  readonly conflict = output<void>();

  protected readonly i18n = inject(I18n);
  protected readonly form = this.builder.group({
    title: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
    start: ['', timeValidators],
    end: ['', timeValidators],
  });
  protected readonly pending = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly timeError = signal<BookingTimeError | null>(null);
  protected readonly formatDay = formatDay;
  protected readonly timeFields = timeFields;
  protected readonly openTimePicker = signal<TimeField | null>(null);

  ngOnInit(): void {
    const times = this.initialTimes() ?? initialBookingTimes(this.date());
    if (times) {
      this.form.patchValue(times);
    }
  }

  protected enterTime(field: TimeField, event: Event): void {
    const input = event.target;
    if (!(input instanceof HTMLInputElement)) {
      return;
    }

    const entered = input.value.trim()
      .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
      .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)));
    const time = /^\d:/.test(entered) ? entered.padStart(5, '0') : entered;
    const control = this.form.controls[field];
    control.setValue(time, { emitModelToViewChange: clockPattern.test(time) });
    control.markAsDirty();
    this.timeError.set(null);
  }

  protected timePickerClosed(field: TimeField): void {
    this.openTimePicker.update((open) => open === field ? null : open);
  }

  protected save(): void {
    if (this.pending()) {
      return;
    }

    this.form.markAllAsTouched();
    this.error.set(null);
    this.timeError.set(null);
    if (this.form.invalid) {
      return;
    }

    const { title, start, end } = this.form.getRawValue();
    const date = this.date();
    const validationError = validateBookingTime(date, start, end);
    if (validationError) {
      this.timeError.set(validationError);
      return;
    }

    this.form.disable({ emitEvent: false });
    this.pending.set(true);
    this.bookings.create({
      roomId: this.room().id,
      title: title.trim(),
      startTime: bookingInstant(date, start).toISOString(),
      endTime: bookingInstant(date, end).toISOString(),
    }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.form.enable({ emitEvent: false });
        this.pending.set(false);
      }),
    ).subscribe({
      next: (booking) => this.created.emit(booking),
      error: (failure: unknown) => {
        const apiError = asApiError(failure);
        this.error.set(apiError);
        if (apiError.info?.messageKey === 'booking_overlap') {
          this.conflict.emit();
        }
      },
    });
  }
}
