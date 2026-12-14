using Core.FilterParamsModels.Books;
using Core.Models.Books;
using Core.SharedModels.Response;
using Services.Generic;

namespace Services.Books;

public interface IBookService : IGenericService<int, BookModel, BookWriteModel, BookFilterParams>
{
    Task<PaginatedResult<BookLookupModel>> GetLookupAsync(
        BookFilterParams filter, CancellationToken cancellationToken);
}
