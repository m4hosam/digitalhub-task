namespace Core.SharedModels.Response;

public sealed record PagingInfo(int CurrentPage, int PageSize, long TotalPages, long TotalItems);
