using System.Linq.Expressions;
using Core.Entities;
using Core.SharedModels.Response;

namespace Core.Repositories;

public interface IGenericRepository<TEntity, TKey>
    where TEntity : AuditedEntity<TKey>
    where TKey : notnull
{
    Task<TProjection?> GetByIdAsync<TProjection>(
        TKey id, Expression<Func<TEntity, TProjection>> projection, CancellationToken cancellationToken)
        where TProjection : class;

    Task<PaginatedResult<TProjection>> GetPageAsync<TProjection>(
        Func<IQueryable<TEntity>, IQueryable<TEntity>> filter,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> order,
        Expression<Func<TEntity, TProjection>> projection,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    ValueTask<TEntity?> FindForWriteAsync(TKey id, CancellationToken cancellationToken);
    void Add(TEntity entity);
    void AddRange(IEnumerable<TEntity> entities);
    void Remove(TEntity entity);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
