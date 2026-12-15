namespace Core.SharedModels.Response;

public sealed record PaginatedResult<T>(IReadOnlyList<T> List, PagingInfo PaginationInfo);
