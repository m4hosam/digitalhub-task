import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { appConfig } from '../../../app.config';
import { apiUrl } from '../../../core/api/api-url';

describe('Room availability', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2027-05-31T21:30:00Z'));
    TestBed.configureTestingModule({ providers: [appConfig.providers, provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  it('searches from the room directory in Cairo time and links results to the selected date', async () => {
    const harness = await RouterTestingHarness.create();
    const directory = harness.navigateByUrl('/rooms');
    const session = await vi.waitFor(() => http.expectOne(apiUrl('/auth/me')));
    session.flush({ data: { id: 'alice', username: 'demo.alice', displayName: 'Alice' }, error: null });
    await directory;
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
    const submit = () => form.dispatchEvent(new Event('submit', { cancelable: true }));
    const availability = apiUrl('/rooms/availability');

    fill(capacity, '1.5');
    submit();
    harness.detectChanges();
    expect(capacity.getAttribute('aria-invalid')).toBe('true');
    http.expectNone((request) => request.url === availability);

    fill(capacity, '8');
    fill(endTime, '08:00');
    submit();
    harness.detectChanges();
    expect(form.textContent).toContain('End time must be after start time.');
    http.expectNone((request) => request.url === availability);

    fill(endTime, '09:30');
    submit();
    const firstSearch = http.expectOne((request) => request.url === availability);
    expect(firstSearch.request.params.get('startTime')).toBe('2027-06-01T05:00:00.000Z');
    expect(firstSearch.request.params.get('endTime')).toBe('2027-06-01T06:30:00.000Z');
    expect(firstSearch.request.params.get('minimumCapacity')).toBe('8');
    expect(firstSearch.request.withCredentials).toBe(true);

    fill(capacity, '15');
    expect(firstSearch.cancelled).toBe(true);
    submit();
    http.expectOne((request) => request.url === availability).flush({ data: [], error: null });
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('No rooms match');

    fill(capacity, '8');
    submit();
    http.expectOne((request) => request.url === availability).flush({
      data: [{ id: 3, name: 'Nile', capacity: 8, floor: 2 }], error: null,
    });
    harness.detectChanges();
    const schedule = harness.routeNativeElement?.querySelector<HTMLAnchorElement>('.room-link');
    expect(schedule?.getAttribute('href')).toBe('/rooms/3/schedule?date=2027-06-01');
    expect(harness.routeNativeElement?.querySelector('app-room-grid')?.textContent).toContain('Nile');
  });
});

function fill(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
