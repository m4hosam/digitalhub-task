import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { appConfig } from '../../../app.config';
import { apiUrl } from '../../../core/api/api-url';
import { AuthService } from '../../../core/auth/auth.service';

const profile = { id: 'new-id', username: 'new.user', displayName: 'New Employee' };
const testPassword = ' room42 ';
const returnUrl = '/rooms/1/schedule?date=2027-06-01#main-content';

describe('Registration flow', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [appConfig.providers, provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('validates input, retries a username conflict, and signs in on the requested schedule', async () => {
    const harness = await RouterTestingHarness.create();
    await navigateAsGuest(harness, http, returnUrl);

    const registerLink = harness.routeNativeElement!.querySelector<HTMLAnchorElement>('a')!;
    expect(registerLink.textContent).toContain('Create an account');
    registerLink.click();
    await vi.waitFor(() => expect(harness.routeNativeElement?.querySelector('#display-name')).toBeTruthy());
    harness.detectChanges();

    const view = harness.routeNativeElement!;
    const displayName = view.querySelector<HTMLInputElement>('#display-name')!;
    const username = view.querySelector<HTMLInputElement>('#username')!;
    const password = view.querySelector<HTMLInputElement>('#password')!;
    const form = view.querySelector('form')!;
    const submit = () => form.dispatchEvent(new Event('submit', { cancelable: true }));

    fill(displayName, '   ');
    fill(username, '-invalid');
    fill(password, 'room123');
    submit();
    harness.detectChanges();
    for (const field of [displayName, username, password]) {
      expect(field.getAttribute('aria-invalid')).toBe('true');
    }
    http.expectNone(apiUrl('/auth/csrf'));

    fill(displayName, ' New Employee ');
    fill(username, 'existing.user');
    fill(password, testPassword);
    submit();
    http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'first-token' }, error: null });
    http.expectOne({ method: 'POST', url: apiUrl('/auth/register') }).flush({
      data: null,
      error: { messageKey: 'username_taken', messageEn: 'This username is already taken.' },
    }, { status: 409, statusText: 'Conflict' });
    harness.detectChanges();
    expect(view.textContent).toContain('This username is already taken.');

    fill(username, ' new.user ');
    submit();
    http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'fresh-token' }, error: null });
    const registration = http.expectOne({ method: 'POST', url: apiUrl('/auth/register') });
    expect(registration.request.withCredentials).toBe(true);
    expect(registration.request.headers.get('X-XSRF-TOKEN')).toBe('fresh-token');
    expect(registration.request.body).toEqual({ username: 'new.user', displayName: 'New Employee', password: testPassword });
    registration.flush({ data: profile, error: null }, {
      status: 201,
      statusText: 'Created',
    });

    http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'login-token' }, error: null });
    const login = http.expectOne({ method: 'POST', url: apiUrl('/auth/login') });
    expect(login.request.withCredentials).toBe(true);
    expect(login.request.headers.get('X-XSRF-TOKEN')).toBe('login-token');
    expect(login.request.body).toEqual({ username: profile.username, password: testPassword });
    login.flush({ data: profile, error: null });

    const rooms = await vi.waitFor(() => {
      harness.detectChanges();
      return http.expectOne(apiUrl('/rooms'));
    });
    rooms.flush({ data: [{ id: 1, name: 'Atlas', capacity: 6, floor: 1 }], error: null });
    const schedule = await vi.waitFor(() => {
      harness.detectChanges();
      return http.expectOne(apiUrl('/rooms/1/bookings?date=2027-06-01'));
    });
    schedule.flush({ data: [], error: null });

    expect(TestBed.inject(Router).url).toBe(returnUrl);
    expect(TestBed.inject(AuthService).user()).toEqual(profile);
    expect(harness.routeNativeElement?.querySelector('app-room-schedule')).toBeTruthy();
  });

  it('returns to sign-in with the account details if automatic sign-in fails', async () => {
    const harness = await RouterTestingHarness.create();
    await navigateAsGuest(harness, http, `/register?returnUrl=${encodeURIComponent(returnUrl)}`);

    const view = harness.routeNativeElement!;
    fill(view.querySelector<HTMLInputElement>('#display-name')!, profile.displayName);
    fill(view.querySelector<HTMLInputElement>('#username')!, profile.username);
    fill(view.querySelector<HTMLInputElement>('#password')!, testPassword);
    view.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'register-token' }, error: null });
    http.expectOne({ method: 'POST', url: apiUrl('/auth/register') }).flush({ data: profile, error: null }, {
      status: 201,
      statusText: 'Created',
    });
    http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'login-token' }, error: null });
    http.expectOne({ method: 'POST', url: apiUrl('/auth/login') }).flush({ data: null, error: null }, {
      status: 429,
      statusText: 'Too Many Requests',
    });

    await vi.waitFor(() => expect(harness.routeNativeElement?.textContent).toContain('Automatic sign-in failed.'));
    const login = harness.routeNativeElement!;
    expect(login.querySelector<HTMLInputElement>('#username')?.value).toBe(profile.username);
    expect(login.querySelector<HTMLInputElement>('#password')?.value).toBe('');
    const router = TestBed.inject(Router);
    expect(router.parseUrl(router.url).queryParams['returnUrl']).toBe(returnUrl);
    expect(TestBed.inject(AuthService).user()).toBeNull();
  });
});

async function navigateAsGuest(harness: RouterTestingHarness, http: HttpTestingController, url: string): Promise<void> {
  const navigation = harness.navigateByUrl(url);
  const session = await vi.waitFor(() => http.expectOne(apiUrl('/auth/me')));
  session.flush({ data: null, error: null }, { status: 401, statusText: 'Unauthorized' });
  await navigation;
}

function fill(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
