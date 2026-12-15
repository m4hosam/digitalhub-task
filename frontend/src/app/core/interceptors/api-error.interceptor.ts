import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ApiError } from '../api/api-error';
import { ApiResponse } from '../api/api-response';
import { apiUrl } from '../api/api-url';

export const apiErrorInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(apiUrl('/'))) {
    return next(request);
  }

  return next(request).pipe(
    catchError((failure: unknown) => {
      if (!(failure instanceof HttpErrorResponse)) {
        return throwError(() => failure);
      }

      const body = failure.error as Partial<ApiResponse<never>> | null;
      const fallback = failure.status === 0 ? 'networkError' : 'requestFailed';
      return throwError(() => new ApiError(failure.status, body?.error ?? null, fallback));
    }),
  );
};
