using Core.FilterParamsModels.Books;
using Core.Models.Books;
using Core.SharedModels.Response;
using Microsoft.AspNetCore.Mvc;
using Services.Books;
using WebApi.Controllers.GenericBase;

namespace WebApi.Controllers.Books;

[Route("api/books")]
public sealed class BooksController(IBookService service)
    : GenericBaseController<int, BookModel, BookWriteModel, IBookService, BookFilterParams>(service)
{
    [HttpGet("lookup")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PaginatedResult<BookLookupModel>>>> GetLookupAsync(
        [FromQuery] BookFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await Service.GetLookupAsync(filter, cancellationToken);
        return Ok(ApiResponse<PaginatedResult<BookLookupModel>>.Success(result));
    }
}
