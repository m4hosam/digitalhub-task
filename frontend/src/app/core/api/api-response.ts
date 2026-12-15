export type ApiResponse<T> = { data: T; error: null } | { data: null; error: ErrorInfo };

export interface ErrorTranslation {
  messageEn?: string | null;
  messageAr?: string | null;
}

export interface ErrorInfo extends ErrorTranslation {
  messageKey: string;
  traceId: string;
  details?: Record<string, readonly ErrorTranslation[]> | null;
}

export interface PaginatedResult<T> {
  list: readonly T[];
  paginationInfo: {
    currentPage: number;
    pageSize: number;
    totalPages: number;
    totalItems: number;
  };
}
