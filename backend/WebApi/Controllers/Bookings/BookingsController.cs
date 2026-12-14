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
[Route("api/bookings")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
public sealed class BookingsController(BookingService bookings) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Book a meeting room")]
    [EndpointDescription("Supply start and end times in ISO 8601 with Z or a numeric UTC offset. The current user is the creator.")]
    [ProducesResponseType<ApiResponse<BookingResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<BookingResponse>>> CreateAsync(
        CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var booking = await bookings.CreateAsync(
            request.RoomId, request.Title, request.StartTime!.Value, request.EndTime!.Value, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BookingResponse>.Success(booking));
    }

    [HttpDelete("{id}")]
    [EndpointSummary("Cancel a booking you created")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> CancelAsync(
        [FromRoute, Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.Range))] int id,
        CancellationToken cancellationToken)
    {
        await bookings.CancelAsync(id, cancellationToken);
        return Ok(ApiResponse<object?>.Success(null));
    }
}
