using System.ComponentModel.DataAnnotations;
using Core.Errors;
using Core.Models.Bookings;
using Core.SharedModels.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Bookings;

namespace WebApi.Controllers.Bookings;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/rooms")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
public sealed class RoomsController(BookingService bookings) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List meeting rooms")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoomResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoomResponse>>>> ListAsync(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<RoomResponse>>.Success(await bookings.ListRoomsAsync(cancellationToken)));

    [HttpGet("{id}/bookings")]
    [EndpointSummary("Get a room's daily schedule")]
    [EndpointDescription("Supply a Cairo calendar date in yyyy-MM-dd format. Bookings are ordered by start time.")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<BookingResponse>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BookingResponse>>>> ScheduleAsync(
        [FromRoute, Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.Range))] int id,
        [FromQuery, Required(ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.Required))] string date,
        CancellationToken cancellationToken)
    {
        var schedule = await bookings.GetScheduleAsync(id, date, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BookingResponse>>.Success(schedule));
    }
}
