using System.Linq.Expressions;
using Core.Entities.Books;
using Core.FilterParamsModels.Books;
using Core.Models.Books;
using Core.Repositories;
using Core.SharedModels.Response;
using Services.Generic;

namespace Services.Books;

public sealed class BookService(IGenericRepository<Book, int> repository)
    : GenericService<Book, int, BookModel, BookWriteModel, BookFilterParams>(repository, Projection, ToModel),
        IBookService
{
    private static readonly Expression<Func<Book, BookModel>> Projection =
        book => new BookModel(book.Id, book.Title, book.Author, book.CreatedAtUtc, book.UpdatedAtUtc, book.Version);

    private static readonly Func<Book, BookModel> ToModel = Projection.Compile();

    public Task<PaginatedResult<BookLookupModel>> GetLookupAsync(
        BookFilterParams filter, CancellationToken cancellationToken) =>
        GetPageAsync(filter, book => new BookLookupModel(book.Id, book.Title), cancellationToken);

    protected override IQueryable<Book> ApplyFilters(IQueryable<Book> query, BookFilterParams filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var title = filter.Title.Trim();
            query = query.Where(book => book.Title.Contains(title));
        }

        if (!string.IsNullOrWhiteSpace(filter.Author))
        {
            var author = filter.Author.Trim();
            query = query.Where(book => book.Author.Contains(author));
        }

        return query;
    }

    protected override IOrderedQueryable<Book> ApplySorting(
        IQueryable<Book> query, string? orderBy, bool descending) => orderBy switch
        {
            "title" => OrderBy(query, book => book.Title, descending),
            "author" => OrderBy(query, book => book.Author, descending),
            _ => base.ApplySorting(query, orderBy, descending)
        };

    protected override Book CreateEntity(BookWriteModel value) => new()
    {
        Title = value.Title.Trim(),
        Author = value.Author.Trim()
    };

    protected override void ApplyUpdate(Book entity, BookWriteModel value)
    {
        entity.Title = value.Title.Trim();
        entity.Author = value.Author.Trim();
    }
}
