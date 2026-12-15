import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { catchError, finalize, map, Observable, of, shareReplay, tap, throwError } from 'rxjs';
import { ApiError } from '../api/api-error';
import { ApiResponse } from '../api/api-response';
import { apiUrl } from '../api/api-url';
import { unwrap } from '../api/unwrap';

export interface UserProfile {
  id: string;
  username: string;
  displayName: string;
}

export interface Credentials {
  username: string;
  password: string;
}

export interface Registration extends Credentials {
  displayName: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly currentUser = signal<UserProfile | null>(null);
  private sessionChecked = false;
  private sessionRequest?: Observable<UserProfile | null>;

  readonly user = this.currentUser.asReadonly();

  checkSession(): Observable<UserProfile | null> {
    if (this.sessionChecked) {
      return of(this.user());
    }

    return (this.sessionRequest ??= this.http.get<ApiResponse<UserProfile>>(apiUrl('/auth/me')).pipe(
      unwrap(),
      tap((user) => this.setUser(user)),
      catchError((error: unknown) => {
        if (error instanceof ApiError && error.status === 401) {
          this.clearSession();
          return of(null);
        }
        return throwError(() => error);
      }),
      finalize(() => { this.sessionRequest = undefined; }),
      shareReplay({ bufferSize: 1, refCount: true }),
    ));
  }

  register(registration: Registration): Observable<UserProfile> {
    return this.http.post<ApiResponse<UserProfile>>(apiUrl('/auth/register'), registration).pipe(unwrap());
  }

  login(credentials: Credentials): Observable<UserProfile> {
    return this.http.post<ApiResponse<UserProfile>>(apiUrl('/auth/login'), credentials).pipe(
      unwrap(),
      tap((user) => this.setUser(user)),
    );
  }

  logout(): Observable<null> {
    return this.http.post<ApiResponse<null>>(apiUrl('/auth/logout'), null).pipe(
      unwrap(),
      tap(() => this.clearSession()),
    );
  }

  getCsrfToken(): Observable<string> {
    return this.http.get<ApiResponse<{ csrfToken: string }>>(apiUrl('/auth/csrf')).pipe(
      unwrap(),
      map(({ csrfToken }) => csrfToken),
    );
  }

  clearSession(): void {
    this.setUser(null);
  }

  private setUser(user: UserProfile | null): void {
    this.currentUser.set(user);
    this.sessionChecked = true;
  }
}
