import {
  afterNextRender, ChangeDetectionStrategy, Component, ElementRef, inject, Injector, signal, viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Button, ButtonDirective } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { InputText } from 'primeng/inputtext';
import { map, merge, of, Subject, switchMap, tap } from 'rxjs';
import { loadState } from '../../../core/api/load-state';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { Loading } from '../../../shared/loading/loading';
import { BookingForm } from '../../bookings/booking-form/booking-form';
import { BookingTimePicker } from '../../bookings/booking-time-picker/booking-time-picker';
import { Booking } from '../../bookings/booking.model';
import {
  bookingInstant, BookingTimeError, BookingTimes, dateKey, datePickerValue, formatDay, initialBookingTimes, isDateKey,
  moveDay, officeToday, openingTime, validateBookingTime,
} from '../../bookings/office-time';
import { RoomGrid } from '../room-grid/room-grid';
import { Room } from '../room.model';
import { RoomsService } from '../rooms.service';

interface AvailabilitySlot {
  date: string;
  times: BookingTimes;
  minimumCapacity: number;
}

interface BookingSelection {
  room: Room;
  slot: AvailabilitySlot;
  bookedBy: string;
  trigger: HTMLButtonElement;
}

@Component({
  selector: 'app-room-availability',
  imports: [
    ReactiveFormsModule, RouterLink, Button, ButtonDirective, DatePicker, InputText, ErrorMessage, Loading,
    RoomGrid, BookingForm, BookingTimePicker,
  ],
  templateUrl: './room-availability.html',
  styleUrl: './room-availability.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomAvailability {
  private readonly rooms = inject(RoomsService);
  private readonly auth = inject(AuthService);
  private readonly injector = inject(Injector);
  private readonly builder = inject(FormBuilder);
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');
  private readonly confirmationHeading = viewChild<ElementRef<HTMLElement>>('confirmationHeading');
  private readonly submitted = new Subject<AvailabilitySlot | null>();
  private readonly now = new Date();
  private readonly today = officeToday(this.now);
  private readonly todayTimes = initialBookingTimes(this.today, this.now);

  protected readonly i18n = inject(I18n);
  protected readonly formatDay = formatDay;
  protected readonly earliestDate = datePickerValue(this.today);
  /** Matches the API's int.MaxValue limit for minimumCapacity. */
  protected readonly maximumCapacity = 2_147_483_647;
  protected readonly form = this.builder.group({
    date: this.builder.control<Date | null>(
      this.todayTimes ? this.earliestDate : datePickerValue(moveDay(this.today, 1)), Validators.required,
    ),
    start: this.builder.nonNullable.control(this.todayTimes?.start ?? openingTime, Validators.required),
    end: this.builder.nonNullable.control(this.todayTimes?.end ?? '09:00', Validators.required),
    capacity: this.builder.control<number | null>(1, [
      Validators.required, Validators.min(1), Validators.max(this.maximumCapacity), Validators.pattern(/^\d+$/),
    ]),
  });
  protected readonly timeError = signal<BookingTimeError | null>(null);
  protected readonly booking = signal<BookingSelection | null>(null);
  protected readonly confirmation = signal<{ title: string; room: Room; date: string } | null>(null);
  // Searches run only on submit. Editing any field emits null, which cancels an in-flight
  // search and clears results so they never describe a slot other than the one in the form.
  protected readonly result = toSignal(merge(
    this.submitted,
    this.form.valueChanges.pipe(tap(() => this.timeError.set(null)), map(() => null)),
  ).pipe(switchMap((slot) => {
    if (!slot) {
      return of(null);
    }

    const startTime = bookingInstant(slot.date, slot.times.start).toISOString();
    const endTime = bookingInstant(slot.date, slot.times.end).toISOString();
    return loadState(this.rooms.findAvailable(startTime, endTime, slot.minimumCapacity)).pipe(
      map((state) => ({ state, slot })),
    );
  })), { initialValue: null });

  protected search(): void {
    this.form.markAllAsTouched();
    this.submitted.next(null);
    this.timeError.set(null);

    const { date, start, end, capacity } = this.form.getRawValue();
    const day = date ? dateKey(date) : null;
    if (!isDateKey(day) || capacity === null || this.form.controls.capacity.invalid) {
      return;
    }

    const error = validateBookingTime(day, start, end);
    if (error) {
      this.timeError.set(error);
      return;
    }

    this.submitted.next({ date: day, times: { start, end }, minimumCapacity: capacity });
  }

  protected openBooking(room: Room, slot: AvailabilitySlot, trigger: HTMLButtonElement): void {
    const user = this.auth.user();
    if (user) {
      this.booking.set({ room, slot, bookedBy: user.displayName, trigger });
    }
  }

  protected closeBooking(): void {
    const trigger = this.booking()?.trigger;
    this.booking.set(null);
    afterNextRender(() => {
      const target = trigger?.isConnected ? trigger : this.heading()?.nativeElement;
      target?.focus({ preventScroll: true });
    }, { injector: this.injector });
  }

  protected refreshAvailability(): void {
    const booking = this.booking();
    if (booking) {
      this.submitted.next(booking.slot);
    }
  }

  protected onCreated(booking: Booking): void {
    const selected = this.booking();
    if (!selected) {
      return;
    }

    this.confirmation.set({ title: booking.title, room: selected.room, date: selected.slot.date });
    this.booking.set(null);
    this.submitted.next(selected.slot);
    afterNextRender(() => this.confirmationHeading()?.nativeElement.focus(), { injector: this.injector });
  }
}
