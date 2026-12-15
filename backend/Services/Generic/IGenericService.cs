using Core.FilterParamsModels;
using Core.Models;
using Core.SharedModels.Response;

namespace Services.Generic;

public interface IGenericService<TKey, TRead, TWrite, in TFilter>
    where TKey : notnull
    where TRead : class
    where TWrite : class
    where TFilter : BaseFilterParams
{
    Task<PaginatedResult<TRead>> GetPageAsync(TFilter filter, CancellationToken cancellationToken);
    Task<TRead> GetByIdAsync(TKey id, CancellationToken cancellationToken);
    Task<TRead> CreateAsync(TWrite value, CancellationToken cancellationToken);
    Task<TRead> UpdateAsync(TKey id, Guid version, TWrite value, CancellationToken cancellationToken);
    Task DeleteAsync(TKey id, Guid version, CancellationToken cancellationToken);
    Task<IReadOnlyList<TRead>> CreateRangeAsync(
        IReadOnlyList<TWrite> values, CancellationToken cancellationToken);
    Task<IReadOnlyList<TRead>> UpdateRangeAsync(
        IReadOnlyList<EntityUpdate<TKey, TWrite>> updates, CancellationToken cancellationToken);
}
