import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { appConfig } from '../../../app.config';
import { apiUrl } from '../../../core/api/api-url';

describe('Room availability', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    const now = Date.parse('2027-05-31T21:30:00Z');
    // The lazy-loaded TZDate reads the native Date prototype when it initializes.
    vi.stubGlobal('Date', new Proxy(Date, {
      construct(target, args, newTarget) {
        return Reflect.construct(target, args.length ? args : [now], newTarget);
      },
    }));
    TestBed.configureTestingModule({ providers: [appConfig.providers, provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    http.verify();
  });

  it('searches from the room directory in Cairo time and links results to the selected date', async () => {
    const harness = await RouterTestingHarness.create();
    await openAsAlice(harness, http, '/rooms');
    const rooms = await vi.waitFor(() => http.expectOne(apiUrl('/rooms')));
    rooms.flush({ data: [], error: null });
    harness.detectChanges();

    harness.routeNativeElement!.querySelector<HTMLAnchorElement>('.availability-link')!.click();
    const form = await vi.waitFor(() => {
      const element = harness.routeNativeElement?.querySelector<HTMLFormElement>('.search-form');
      expect(element).toBeTruthy();
      return element!;
    });
    const capacity = form.querySelector<HTMLInputElement>('#availability-capacity')!;
    const endTime = form.querySelector<HTMLInputElement>('#availability-end')!;
    const availability = apiUrl('/rooms/availability');

    fill(capacity, '1.5');
    submit(form);
    harness.detectChanges();
    expect(capacity.getAttribute('aria-invalid')).toBe('true');
    http.expectNone((request) => request.url === availability);

    fill(capacity, '8');
    fill(endTime, '08:00');
    submit(form);
    harness.detectChanges();
    expect(form.textContent).toContain('End time must be after start time.');
    expect(endTime.getAttribute('aria-describedby')).toBe('availability-time-error');
    http.expectNone((request) => request.url === availability);

    fill(endTime, '09:29');
    const endPicker = form.querySelector<HTMLButtonElement>('button[aria-label="Choose end time"]')!;
    endPicker.click();
    harness.detectChanges();
    const panel = document.body.querySelector<HTMLElement>('[role="dialog"][aria-label="Choose end time"]')!;
    const incrementMinute = panel.querySelector<HTMLButtonElement>('.p-datepicker-minute-picker button')!;
    incrementMinute.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }));
    incrementMinute.dispatchEvent(new KeyboardEvent('keyup', { key: 'Enter', bubbles: true }));
    expect(endTime.value).toBe('09:30');
    endPicker.click();

    submit(form);
    const firstSearch = http.expectOne((request) => request.url === availability);
    expect(firstSearch.request.params.get('startTime')).toBe('2027-06-01T05:00:00.000Z');
    expect(firstSearch.request.params.get('endTime')).toBe('2027-06-01T06:30:00.000Z');
    expect(firstSearch.request.params.get('minimumCapacity')).toBe('8');
    expect(firstSearch.request.withCredentials).toBe(true);

    fill(capacity, '15');
    expect(firstSearch.cancelled).toBe(true);
    submit(form);
    http.expectOne((request) => request.url === availability).flush({ data: [], error: null });
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('No rooms match');

    fill(capacity, '8');
    submit(form);
    http.expectOne((request) => request.url === availability).flush({
      data: [{ id: 3, name: 'Nile', capacity: 8, floor: 2 }], error: null,
    });
    harness.detectChanges();
    const schedule = harness.routeNativeElement?.querySelector<HTMLAnchorElement>('.room-link');
    expect(schedule?.getAttribute('href')).toBe('/rooms/3/schedule?date=2027-06-01');
    expect(harness.routeNativeElement?.querySelector('app-room-grid')?.textContent).toContain('Nile');
  });

  it('refreshes availability after booking and links the confirmation to the booked schedule', async () => {
    const harness = await RouterTestingHarness.create();
    await openAsAlice(harness, http, '/rooms/availability');
    const view = harness.routeNativeElement!;
    const nile = { id: 3, name: 'Nile', capacity: 8, floor: 2 };
    const lotus = { id: 4, name: 'Lotus', capacity: 10, floor: 2 };
    const startTime = '2027-06-03T08:15:00.000Z';
    const endTime = '2027-06-03T09:45:00.000Z';
    const flushSearch = (rooms: typeof nile[]) => {
      const search = http.expectOne((request) => request.url === apiUrl('/rooms/availability'));
      expect(search.request.params.get('startTime')).toBe(startTime);
      expect(search.request.params.get('endTime')).toBe(endTime);
      expect(search.request.params.get('minimumCapacity')).toBe('8');
      search.flush({ data: rooms, error: null });
      harness.detectChanges();
    };

    view.querySelector<HTMLInputElement>('#availability-date')!.dispatchEvent(new FocusEvent('focus'));
    harness.detectChanges();
    view.querySelector<HTMLElement>('[data-date="2027-5-3"]')!.click();
    fill(view.querySelector<HTMLInputElement>('#availability-start')!, '١١:١٥');
    fill(view.querySelector<HTMLInputElement>('#availability-end')!, '۱۲:۴۵');
    fill(view.querySelector<HTMLInputElement>('#availability-capacity')!, '8');
    submit(view.querySelector('.search-form')!);
    flushSearch([nile, lotus]);
    expect(view.querySelectorAll('.book-button')).toHaveLength(2);

    const openBooking = (name: string) => {
      view.querySelector<HTMLButtonElement>(`.book-button[aria-label*="${name}"]`)!.click();
      harness.detectChanges();
      const form = view.querySelector<HTMLFormElement>('.booking-form')!;
      expect(form.querySelector<HTMLInputElement>('#booking-start')?.value).toBe('11:15');
      expect(form.querySelector<HTMLInputElement>('#booking-end')?.value).toBe('12:45');
      expect(form.querySelector<HTMLInputElement>('#booked-by')?.value).toBe('Alice');
      expect(view.querySelector('.booking-day')?.textContent).toContain('3 June 2027');
      return form;
    };
    const submitBooking = (form: HTMLFormElement, roomId: number) => {
      fill(form.querySelector<HTMLInputElement>('#booking-title')!, 'Sprint planning');
      submit(form);
      http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'booking-token' }, error: null });
      const booking = http.expectOne({ method: 'POST', url: apiUrl('/bookings') });
      expect(booking.request.body).toEqual({ roomId, title: 'Sprint planning', startTime, endTime });
      return booking;
    };

    const nileForm = openBooking('Nile');
    const nileTitle = nileForm.querySelector<HTMLInputElement>('#booking-title')!;
    nileTitle.dispatchEvent(new FocusEvent('blur'));
    harness.detectChanges();
    expect(nileTitle.getAttribute('aria-invalid')).toBe('false');
    expect(nileForm.querySelector('#title-error')).toBeNull();

    submit(nileForm);
    harness.detectChanges();
    expect(nileTitle.getAttribute('aria-describedby')).toBe('title-error');
    http.expectNone(apiUrl('/bookings'));

    submitBooking(nileForm, nile.id).flush({
      data: null, error: { messageKey: 'booking_overlap', messageEn: 'This room is already booked for that time.' },
    }, { status: 409, statusText: 'Conflict' });
    flushSearch([lotus]);
    expect(nileForm.textContent).toContain('This room is already booked for that time.');
    expect(view.querySelector('.booking-confirmation')).toBeNull();
    nileForm.querySelector<HTMLButtonElement>('.form-actions button[type="button"]')!.click();
    harness.detectChanges();

    const booked = {
      id: 12, roomId: lotus.id, title: 'Sprint planning', bookedBy: 'Alice', startTime, endTime,
      createdAt: '2027-05-31T21:30:00Z', canCancel: true,
    };
    const lotusForm = openBooking('Lotus');
    const lotusTitle = lotusForm.querySelector<HTMLInputElement>('#booking-title')!;
    fill(lotusTitle, '   ');
    lotusTitle.dispatchEvent(new FocusEvent('blur'));
    harness.detectChanges();
    expect(lotusTitle.getAttribute('aria-describedby')).toBe('title-error');

    submitBooking(lotusForm, lotus.id).flush({ data: booked, error: null }, {
      status: 201, statusText: 'Created',
    });
    harness.detectChanges();
    const confirmation = view.querySelector('.booking-confirmation')!;
    expect(confirmation.textContent).toContain('Room booked');
    expect(confirmation.textContent).toContain('Sprint planning');
    expect(confirmation.textContent).toContain('Lotus');
    expect(confirmation.textContent).toContain('3 June 2027');
    flushSearch([]);
    expect(view.querySelector('.booking-form')).toBeNull();
    expect(view.textContent).toContain('No rooms match');

    const scheduleLink = confirmation.querySelector<HTMLAnchorElement>('a')!;
    expect(scheduleLink.textContent).toContain('View schedule');
    expect(scheduleLink.getAttribute('href')).toBe('/rooms/4/schedule?date=2027-06-03');
    scheduleLink.click();
    const rooms = await vi.waitFor(() => {
      harness.detectChanges();
      return http.expectOne(apiUrl('/rooms'));
    });
    rooms.flush({ data: [nile, lotus], error: null });
    const schedule = await vi.waitFor(() => {
      harness.detectChanges();
      return http.expectOne(apiUrl('/rooms/4/bookings?date=2027-06-03'));
    });
    schedule.flush({ data: [booked], error: null });
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('.booking-info')?.textContent).toContain('Sprint planning');
  });
});

async function openAsAlice(harness: RouterTestingHarness, http: HttpTestingController, url: string): Promise<void> {
  const navigation = harness.navigateByUrl(url);
  const session = await vi.waitFor(() => http.expectOne(apiUrl('/auth/me')));
  session.flush({ data: { id: 'alice', username: 'demo.alice', displayName: 'Alice' }, error: null });
  await navigation;
}

function fill(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input', { bubbles: true }));
}

function submit(form: HTMLFormElement): void {
  form.dispatchEvent(new Event('submit', { cancelable: true }));
}
