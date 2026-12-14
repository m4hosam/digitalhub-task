import { ErrorInfo } from './api-response';

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly info: ErrorInfo | null,
    fallback: string,
  ) {
    super(info?.messageEn || fallback);
    this.name = 'ApiError';
  }

  get details(): readonly string[] {
    const messages = Object.values(this.info?.details ?? {}).flatMap((field) =>
      field.map((translation) => translation.messageEn),
    );
    return [...new Set(messages)];
  }
}

export function asApiError(error: unknown): ApiError {
  return error instanceof ApiError
    ? error
    : new ApiError(0, null, 'Something went wrong. Please try again.');
}
