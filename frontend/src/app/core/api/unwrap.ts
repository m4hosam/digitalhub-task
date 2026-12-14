import { map, OperatorFunction } from 'rxjs';
import { ApiError } from './api-error';
import { ApiResponse } from './api-response';

export function unwrap<T>(): OperatorFunction<ApiResponse<T>, T> {
  return map((response) => {
    if (response.error !== null) {
      throw new ApiError(200, response.error, 'The request could not be completed.');
    }
    return response.data;
  });
}
