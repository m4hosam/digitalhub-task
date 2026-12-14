import { ar } from '../i18n/ar';
import { en } from '../i18n/en';
import type { Language } from '../i18n/i18n';
import { ErrorInfo, ErrorTranslation } from './api-response';

type ErrorFallback = 'networkError' | 'requestFailed' | 'unexpectedError';

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly info: ErrorInfo | null,
    private readonly fallback: ErrorFallback,
  ) {
    super(translateError(info, 'en') ?? en[fallback]);
    this.name = 'ApiError';
  }

  messageFor(language: Language): string {
    return translateError(this.info, language) ?? (language === 'ar' ? ar : en)[this.fallback];
  }

  detailsFor(language: Language): readonly string[] {
    const messages = Object.values(this.info?.details ?? {}).flatMap((field) =>
      field.map((translation) => translateError(translation, language)),
    );
    return [...new Set(messages.filter((message) => message !== undefined))];
  }
}

function translateError(translation: ErrorTranslation | null, language: Language): string | undefined {
  const english = typeof translation?.messageEn === 'string' ? translation.messageEn.trim() : undefined;
  const arabic = typeof translation?.messageAr === 'string' ? translation.messageAr.trim() : undefined;
  return (language === 'ar' ? arabic || english : english || arabic) || undefined;
}

export function asApiError(error: unknown): ApiError {
  return error instanceof ApiError
    ? error
    : new ApiError(0, null, 'unexpectedError');
}
