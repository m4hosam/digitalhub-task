using Core.FilterParamsModels;
using Core.Models.Rooms;
using Core.SharedModels.Response;
using Infrastructure.Persistence.Queries;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers.Rooms;

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(RoomQueries roomQueries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResult<RoomDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PaginatedResult<RoomDto>>>> GetAsync(
        [FromQuery] PagingParams paging, CancellationToken cancellationToken)
    {
        var page = await roomQueries.GetPageAsync(paging, cancellationToken);
        return Ok(ApiResponse<PaginatedResult<RoomDto>>.Success(page));
    }
}
