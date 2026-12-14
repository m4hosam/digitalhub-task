using System.Linq.Expressions;
using Core.Entities;
using Core.Errors;
using Core.Exceptions;
using Core.Repositories;
using Core.SharedModels.Response;
using Infrastructure.Persistence.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public sealed class GenericRepository<TEntity, TKey>(ApplicationDbContext context)
    : IGenericRepository<TEntity, TKey>
    where TEntity : AuditedEntity<TKey>
    where TKey : notnull
{
    private const int PrimaryKeyConstraint = 1555;
    private const int UniqueConstraint = 2067;
    private const int ForeignKeyConstraint = 787;
    private readonly DbSet<TEntity> _entities = context.Set<TEntity>();

    public Task<TProjection?> GetByIdAsync<TProjection>(
        TKey id, Expression<Func<TEntity, TProjection>> projection, CancellationToken cancellationToken)
        where TProjection : class
        => _entities.AsNoTracking()
            .Where(entity => entity.Id.Equals(id))
            .Select(projection)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PaginatedResult<TProjection>> GetPageAsync<TProjection>(
        Func<IQueryable<TEntity>, IQueryable<TEntity>> filter,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> order,
        Expression<Func<TEntity, TProjection>> projection,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = filter(_entities.AsNoTracking());
        var offset = checked((pageNumber - 1) * pageSize);
        var page = order(filtered).ThenBy(entity => entity.Id).Skip(offset).Take(pageSize).Select(projection);

        var totalItems = await filtered.LongCountAsync(cancellationToken);
        var totalPages = totalItems / pageSize + (totalItems % pageSize == 0 ? 0 : 1);
        var items = await page.ToListAsync(cancellationToken);

        return new PaginatedResult<TProjection>(
            items, new PagingInfo(pageNumber, pageSize, totalPages, totalItems));
    }

    public ValueTask<TEntity?> FindForWriteAsync(TKey id, CancellationToken cancellationToken) =>
        _entities.FindAsync([id], cancellationToken);

    public void Add(TEntity entity) => _entities.Add(entity);

    public void AddRange(IEnumerable<TEntity> entities) => _entities.AddRange(entities);

    public void Remove(TEntity entity) => _entities.Remove(entity);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConflictException(ErrorKeys.StaleVersion, innerException: exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: PrimaryKeyConstraint or UniqueConstraint
        })
        {
            throw new ConflictException(ErrorKeys.DuplicateRecord, innerException: exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: ForeignKeyConstraint
        })
        {
            throw new ConflictException(ErrorKeys.RelatedRecordConflict, innerException: exception);
        }
    }
}
