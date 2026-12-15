import { catchError, map, Observable, of, startWith } from 'rxjs';
import { ApiError, asApiError } from './api-error';

export type LoadState<T> =
  | { status: 'loading' }
  | { status: 'ready'; data: T }
  | { status: 'error'; error: ApiError };

export function loadState<T>(request: Observable<T>): Observable<LoadState<T>> {
  return request.pipe(
    map((data): LoadState<T> => ({ status: 'ready', data })),
    catchError((error: unknown) => of({ status: 'error', error: asApiError(error) } as const)),
    startWith({ status: 'loading' } as const),
  );
}
