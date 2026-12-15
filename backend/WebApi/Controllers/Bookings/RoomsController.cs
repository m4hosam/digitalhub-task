using System.ComponentModel.DataAnnotations;
using Core.Errors;
using Core.Models.Bookings;
using Core.SharedModels.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Bookings;
using WebApi.Responses;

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

    [HttpGet("availability")]
    [EndpointSummary("Find available meeting rooms")]
    [EndpointDescription("Supply a future booking slot as ISO 8601 timestamps with Z or a numeric UTC offset, and a positive minimum capacity.")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoomResponse>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoomResponse>>>> FindAvailableAsync(
        [FromQuery] FindAvailableRoomsRequest request, CancellationToken cancellationToken)
    {
        if (!FindAvailableRoomsRequest.TryParseTimestamp(request.StartTime, out var startTime))
        {
            ModelState.AddModelError("startTime", ValidationMessages.BookingTimestamp);
        }
        if (!FindAvailableRoomsRequest.TryParseTimestamp(request.EndTime, out var endTime))
        {
            ModelState.AddModelError("endTime", ValidationMessages.BookingTimestamp);
        }
        if (!ModelState.IsValid)
        {
            return ApiErrorResponses.FromModelState(ControllerContext);
        }

        var rooms = await bookings.FindAvailableRoomsAsync(startTime, endTime, request.MinimumCapacity!.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<RoomResponse>>.Success(rooms));
    }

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
