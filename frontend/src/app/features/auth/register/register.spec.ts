import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { appConfig } from '../../../app.config';
import { apiUrl } from '../../../core/api/api-url';
import { AuthService } from '../../../core/auth/auth.service';

describe('Registration flow', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('validates input, retries a username conflict, and returns the new user to sign-in', async () => {
    TestBed.configureTestingModule({ providers: [appConfig.providers, provideHttpClientTesting()] });
    const harness = await RouterTestingHarness.create();
    const http = TestBed.inject(HttpTestingController);
    const returnUrl = '/rooms/1/schedule?date=2027-06-01';
    const signIn = harness.navigateByUrl(`/login?returnUrl=${encodeURIComponent(returnUrl)}`);
    const session = await vi.waitFor(() => http.expectOne(apiUrl('/auth/me')));
    session.flush({ data: null, error: null }, { status: 401, statusText: 'Unauthorized' });
    await signIn;

    const registerLink = harness.routeNativeElement!.querySelector<HTMLAnchorElement>('a')!;
    expect(registerLink.textContent).toContain('Create an account');
    registerLink.click();
    await vi.waitFor(() => expect(harness.routeNativeElement?.querySelector('#display-name')).toBeTruthy());

    const view = harness.routeNativeElement!;
    const displayName = view.querySelector<HTMLInputElement>('#display-name')!;
    const username = view.querySelector<HTMLInputElement>('#username')!;
    const password = view.querySelector<HTMLInputElement>('#password')!;
    const form = view.querySelector('form')!;
    const submit = () => form.dispatchEvent(new Event('submit', { cancelable: true }));

    fill(displayName, '   ');
    fill(username, '-invalid');
    fill(password, 'short');
    submit();
    harness.detectChanges();
    for (const field of [displayName, username, password]) {
      expect(field.getAttribute('aria-invalid')).toBe('true');
    }
    http.expectNone(apiUrl('/auth/csrf'));

    const testPassword = ' a test passphrase ';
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
    registration.flush({ data: { id: 'new-id', username: 'new.user', displayName: 'New Employee' }, error: null }, {
      status: 201,
      statusText: 'Created',
    });

    await vi.waitFor(() => expect(harness.routeNativeElement?.textContent).toContain('Your account was created.'));
    const login = harness.routeNativeElement!;
    expect(login.querySelector<HTMLInputElement>('#username')?.value).toBe('new.user');
    expect(login.querySelector<HTMLInputElement>('#password')?.value).toBe('');
    const router = TestBed.inject(Router);
    expect(router.parseUrl(router.url).queryParams['returnUrl']).toBe(returnUrl);
    expect(TestBed.inject(AuthService).user()).toBeNull();
  });
});

function fill(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
