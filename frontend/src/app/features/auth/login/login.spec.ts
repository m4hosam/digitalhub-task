import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { expect, it, vi } from 'vitest';
import { appConfig } from '../../../app.config';
import { apiUrl } from '../../../core/api/api-url';
import { AuthService } from '../../../core/auth/auth.service';

it('shows both demo accounts and signs in when a demo account is selected', async () => {
  TestBed.configureTestingModule({ providers: [appConfig.providers, provideHttpClientTesting()] });
  const http = TestBed.inject(HttpTestingController);
  const harness = await RouterTestingHarness.create();

  const navigation = harness.navigateByUrl('/login');
  const session = await vi.waitFor(() => http.expectOne(apiUrl('/auth/me')));
  session.flush({ data: null, error: null }, { status: 401, statusText: 'Unauthorized' });
  await navigation;

  const [alice, bob] = harness.routeNativeElement!.querySelectorAll<HTMLButtonElement>('.demo-accounts button');
  expect(alice?.textContent).toContain('Demo Alice');
  expect(bob?.textContent).toContain('Demo Bob');
  alice.click();

  http.expectOne(apiUrl('/auth/csrf')).flush({ data: { csrfToken: 'demo-token' }, error: null });
  const login = http.expectOne({ method: 'POST', url: apiUrl('/auth/login') });
  expect(login.request.body).toEqual({ username: 'demo.alice', password: 'Password123!' });
  const profile = { id: 'alice-id', username: 'demo.alice', displayName: 'Demo Alice' };
  login.flush({ data: profile, error: null });

  const rooms = await vi.waitFor(() => {
    harness.detectChanges();
    return http.expectOne(apiUrl('/rooms'));
  });
  rooms.flush({ data: [], error: null });
  expect(TestBed.inject(AuthService).user()).toEqual(profile);
  http.verify();
});
