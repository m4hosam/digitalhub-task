import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { switchMap, tap } from 'rxjs';
import { apiUrl } from '../api/api-url';
import { AuthService } from '../auth/auth.service';

const readMethods = new Set(['GET', 'HEAD', 'OPTIONS']);

export const apiSessionInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(apiUrl('/'))) {
    return next(request);
  }

  const auth = inject(AuthService);
  const router = inject(Router);
  const credentialed = request.clone({ withCredentials: true });
  const response = readMethods.has(request.method)
    ? next(credentialed)
    : auth.getCsrfToken().pipe(
        switchMap((csrfToken) =>
          next(credentialed.clone({ setHeaders: { 'X-XSRF-TOKEN': csrfToken } })),
        ),
      );

  return response.pipe(
    tap({
      error: (error: unknown) => {
        if (
          error instanceof HttpErrorResponse &&
          error.status === 401 &&
          !request.url.startsWith(apiUrl('/auth/')) &&
          auth.user()
        ) {
          auth.clearSession();
          void router.navigate(['/login'], {
            queryParams: { returnUrl: router.url, expired: '1' },
          });
        }
      },
    }),
  );
};
