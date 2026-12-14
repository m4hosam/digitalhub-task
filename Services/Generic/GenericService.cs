using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Core.Entities;
using Core.Errors;
using Core.Exceptions;
using Core.FilterParamsModels;
using Core.Models;
using Core.Repositories;
using Core.SharedModels.Response;

namespace Services.Generic;

public abstract class GenericService<TEntity, TKey, TRead, TWrite, TFilter>(
    IGenericRepository<TEntity, TKey> repository,
    Expression<Func<TEntity, TRead>> projection,
    Func<TEntity, TRead> toModel) : IGenericService<TKey, TRead, TWrite, TFilter>
    where TEntity : AuditedEntity<TKey>
    where TKey : notnull
    where TRead : class
    where TWrite : class
    where TFilter : BaseFilterParams
{
    public Task<PaginatedResult<TRead>> GetPageAsync(TFilter filter, CancellationToken cancellationToken) =>
        GetPageAsync(filter, projection, cancellationToken);

    public async Task<TRead> GetByIdAsync(TKey id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, projection, cancellationToken) ?? throw MissingRecord();

    public async Task<TRead> CreateAsync(TWrite value, CancellationToken cancellationToken)
    {
        Validate(value);
        await ValidateWriteAsync(value, null, cancellationToken);

        var entity = CreateEntity(value);
        repository.Add(entity);
        await repository.SaveChangesAsync(cancellationToken);
        return toModel(entity);
    }

    public async Task<TRead> UpdateAsync(TKey id, Guid version, TWrite value, CancellationToken cancellationToken)
    {
        Validate(value);
        var entity = await FindForWriteAsync(id, version, cancellationToken);
        await ValidateWriteAsync(value, entity, cancellationToken);

        ApplyUpdate(entity, value);
        await repository.SaveChangesAsync(cancellationToken);
        return toModel(entity);
    }

    public virtual async Task DeleteAsync(TKey id, Guid version, CancellationToken cancellationToken)
    {
        var entity = await FindForWriteAsync(id, version, cancellationToken);
        repository.Remove(entity);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TRead>> CreateRangeAsync(
        IReadOnlyList<TWrite> values, CancellationToken cancellationToken)
    {
        if (values.Count == 0)
        {
            return [];
        }

        var entities = new List<TEntity>(values.Count);
        foreach (var value in values)
        {
            Validate(value);
            await ValidateWriteAsync(value, null, cancellationToken);
            entities.Add(CreateEntity(value));
        }

        repository.AddRange(entities);
        await repository.SaveChangesAsync(cancellationToken);
        return entities.ConvertAll(entity => toModel(entity));
    }

    public async Task<IReadOnlyList<TRead>> UpdateRangeAsync(
        IReadOnlyList<EntityUpdate<TKey, TWrite>> updates, CancellationToken cancellationToken)
    {
        if (updates.Count == 0)
        {
            return [];
        }

        var ids = new HashSet<TKey>();
        var changes = new List<(TEntity Entity, TWrite Value)>(updates.Count);

        foreach (var update in updates)
        {
            if (!ids.Add(update.Id))
            {
                throw new BusinessValidationException(ErrorKeys.DuplicateId);
            }

            Validate(update.Value);
            var entity = await FindForWriteAsync(update.Id, update.Version, cancellationToken);
            await ValidateWriteAsync(update.Value, entity, cancellationToken);
            changes.Add((entity, update.Value));
        }

        foreach (var (entity, value) in changes)
        {
            ApplyUpdate(entity, value);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return changes.ConvertAll(change => toModel(change.Entity));
    }

    protected Task<PaginatedResult<TProjection>> GetPageAsync<TProjection>(
        TFilter filter, Expression<Func<TEntity, TProjection>> select, CancellationToken cancellationToken)
    {
        Validate(filter);
        var descending = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return repository.GetPageAsync(
            query => ApplyFilters(query, filter),
            query => ApplySorting(query, filter.OrderBy?.Trim().ToLowerInvariant(), descending),
            select, filter.PageNumber, filter.PageSize, cancellationToken);
    }

    protected virtual IQueryable<TEntity> ApplyFilters(IQueryable<TEntity> query, TFilter filter) => query;

    protected virtual IOrderedQueryable<TEntity> ApplySorting(
        IQueryable<TEntity> query, string? orderBy, bool descending) => orderBy switch
        {
            null or "" or "id" => OrderBy(query, entity => entity.Id, descending),
            _ => throw new BusinessValidationException(ErrorKeys.InvalidSortField)
        };

    protected static IOrderedQueryable<TEntity> OrderBy<TSort>(
        IQueryable<TEntity> query, Expression<Func<TEntity, TSort>> key, bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);

    protected abstract TEntity CreateEntity(TWrite value);

    protected abstract void ApplyUpdate(TEntity entity, TWrite value);

    protected virtual Task ValidateWriteAsync(
        TWrite value, TEntity? existingEntity, CancellationToken cancellationToken) => Task.CompletedTask;

    protected async ValueTask<TEntity> FindForWriteAsync(TKey id, Guid version, CancellationToken cancellationToken)
    {
        if (version == Guid.Empty)
        {
            throw new BusinessValidationException(ErrorKeys.VersionRequired);
        }

        var entity = await repository.FindForWriteAsync(id, cancellationToken) ?? throw MissingRecord();
        if (entity.Version != version)
        {
            throw new ConflictException(ErrorKeys.StaleVersion);
        }

        return entity;
    }

    private static NotFoundException MissingRecord() => new(ErrorKeys.RecordNotFound);

    private static void Validate(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true))
        {
            return;
        }

        var errors = results
            .SelectMany(result => result.MemberNames.DefaultIfEmpty()
                .Select(member => (Member: member ?? string.Empty,
                    Translation: ValidationMessages.GetTranslations(result.ErrorMessage))))
            .GroupBy(error => error.Member)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Translation).ToArray());
        throw new BusinessValidationException(ErrorKeys.ValidationFailed, errors: errors);
    }
}
