import {
  ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, Injector, signal, viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { BehaviorSubject, combineLatest, finalize, interval, map, of, switchMap } from 'rxjs';
import { ApiError, asApiError } from '../../../core/api/api-error';
import { loadState, LoadState } from '../../../core/api/load-state';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { restoreFocus } from '../../../shared/focus/restore-focus';
import { Loading } from '../../../shared/loading/loading';
import { BookingForm } from '../../bookings/booking-form/booking-form';
import { Booking } from '../../bookings/booking.model';
import { BookingsService } from '../../bookings/bookings.service';
import {
  dateKey, datePickerValue, formatBookingTime, formatDay, initialBookingTimes, isDateKey, moveDay, officeToday,
} from '../../bookings/office-time';
import { Room } from '../room.model';
import { RoomsService } from '../rooms.service';

const loadingRooms: LoadState<readonly Room[]> = { status: 'loading' };
const loadingSchedule: LoadState<readonly Booking[]> = { status: 'loading' };

@Component({
  selector: 'app-room-schedule',
  imports: [FormsModule, RouterLink, Button, DatePicker, Loading, ErrorMessage, BookingForm],
  templateUrl: './room-schedule.html',
  styleUrl: './room-schedule.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomSchedule {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly rooms = inject(RoomsService);
  private readonly bookings = inject(BookingsService);
  private readonly confirmations = inject(ConfirmationService);
  private readonly messages = inject(MessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly dayHeading = viewChild<ElementRef<HTMLElement>>('dayHeading');

  private readonly reloadRooms = new BehaviorSubject<void>(undefined);
  private readonly reloadSchedule = new BehaviorSubject<void>(undefined);
  private readonly params = toSignal(this.route.paramMap, { requireSync: true });
  private readonly queryParams = toSignal(this.route.queryParamMap, { requireSync: true });
  private readonly now = toSignal(interval(30_000).pipe(map(() => new Date())), { initialValue: new Date() });

  protected readonly i18n = inject(I18n);
  protected readonly today = computed(() => officeToday(this.now()));
  protected readonly date = computed(() => {
    const supplied = this.queryParams().get('date');
    return isDateKey(supplied) ? supplied : this.today();
  });
  protected readonly calendarDate = computed(() => datePickerValue(this.date()));
  protected readonly roomsState = toSignal(
    this.reloadRooms.pipe(switchMap(() => loadState(this.rooms.list()))),
    { initialValue: loadingRooms },
  );
  protected readonly room = computed(() => {
    const state = this.roomsState();
    const id = this.params().get('id');
    if (state.status !== 'ready' || !id || !/^\d+$/.test(id)) {
      return undefined;
    }
    return state.data.find((room) => room.id === Number(id));
  });
  // Reload the schedule when the room or date changes, or when loadSchedule() is called.
  // Each result is tagged with the selection it was requested for, so `schedule` shows
  // "loading" instead of a previous day's bookings while the new request is in flight.
  private readonly selection = computed(() => ({ roomId: this.room()?.id, date: this.date() }));
  private readonly scheduleResult = toSignal(
    combineLatest([toObservable(this.selection), this.reloadSchedule]).pipe(
      switchMap(([selection]) => {
        const request = selection.roomId
          ? loadState(this.bookings.schedule(selection.roomId, selection.date))
          : of(loadingSchedule);
        return request.pipe(map((state) => ({ selection, state })));
      }),
    ),
  );
  protected readonly schedule = computed(() => {
    const result = this.scheduleResult();
    return result?.selection === this.selection() ? result.state : loadingSchedule;
  });
  protected readonly canBook = computed(() => {
    if (this.schedule().status !== 'ready') {
      return false;
    }
    return initialBookingTimes(this.date(), this.now()) !== null;
  });
  protected readonly slot = signal<{ room: Room; date: string; trigger: HTMLElement } | null>(null);
  protected readonly cancelling = signal<number | null>(null);
  protected readonly cancelError = signal<ApiError | null>(null);
  protected readonly formatDay = formatDay;
  protected readonly time = formatBookingTime;

  protected changeDay(days: number): void {
    this.goToDate(moveDay(this.date(), days));
  }

  protected pickDate(date: Date | null): void {
    if (date) {
      this.goToDate(dateKey(date));
    }
  }

  protected goToDate(date: string): void {
    if (date === this.date() || !isDateKey(date)) {
      return;
    }
    this.cancelError.set(null);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { date },
      replaceUrl: true,
    });
  }

  protected loadRooms(): void {
    this.reloadRooms.next();
  }

  protected loadSchedule(): void {
    this.reloadSchedule.next();
  }

  protected openBooking(room: Room, event: MouseEvent): void {
    const date = this.date();
    if (initialBookingTimes(date)) {
      this.slot.set({ room, date, trigger: event.currentTarget as HTMLElement });
    } else {
      // The office closed for the day while the page was open: refresh so "New booking" disables.
      this.loadSchedule();
    }
  }

  protected closeBooking(): void {
    const trigger = this.slot()?.trigger;
    this.slot.set(null);
    this.focusAfterRender(trigger);
  }

  protected onCreated(booking: Booking): void {
    this.slot.set(null);
    this.loadSchedule();
    this.messages.add({ severity: 'success', summary: this.i18n.t('bookingCreated'), detail: booking.title });
    this.focusAfterRender();
  }

  protected confirmCancel(event: MouseEvent, booking: Booking): void {
    this.confirmations.confirm({
      target: event.currentTarget as HTMLElement,
      header: this.i18n.t('cancelBookingQuestion'),
      message: this.i18n.t('cancelBookingExplanation', booking.title),
      icon: 'pi pi-exclamation-triangle',
      acceptButtonProps: { label: this.i18n.t('cancelBooking'), severity: 'danger' },
      rejectButtonProps: { label: this.i18n.t('keepBooking'), severity: 'secondary', outlined: true },
      accept: () => this.cancelBooking(booking),
    });
  }

  private cancelBooking(booking: Booking): void {
    if (this.cancelling() !== null) {
      return;
    }
    this.cancelError.set(null);
    this.cancelling.set(booking.id);
    this.bookings.cancel(booking.id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.cancelling.set(null)),
    ).subscribe({
      next: () => {
        this.loadSchedule();
        this.messages.add({ severity: 'success', summary: this.i18n.t('bookingCancelled'), detail: booking.title });
        this.focusAfterRender();
      },
      error: (failure: unknown) => {
        const error = asApiError(failure);
        this.cancelError.set(error);
        if (error.status === 404) {
          this.loadSchedule();
        }
      },
    });
  }

  private focusAfterRender(trigger?: HTMLElement): void {
    restoreFocus(this.injector, trigger, () => this.dayHeading()?.nativeElement);
  }
}
