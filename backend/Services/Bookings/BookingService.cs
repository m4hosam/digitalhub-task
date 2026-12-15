using System.Globalization;
using Core.Auditing;
using Core.Entities.Bookings;
using Core.Errors;
using Core.Exceptions;
using Core.Models.Bookings;
using Core.Repositories;

namespace Services.Bookings;

public sealed class BookingService(IBookingRepository repository, ICurrentUser currentUser, TimeProvider clock)
{
    private static readonly TimeZoneInfo OfficeTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    private static readonly TimeOnly OpeningTime = new(8, 0);
    private static readonly TimeOnly ClosingTime = new(20, 0);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    public Task<IReadOnlyList<RoomResponse>> ListRoomsAsync(CancellationToken cancellationToken) =>
        repository.ListRoomsAsync(cancellationToken);

    public Task<IReadOnlyList<RoomResponse>> FindAvailableRoomsAsync(
        DateTimeOffset startTime, DateTimeOffset endTime, int minimumCapacity, CancellationToken cancellationToken)
    {
        ValidateBookingTime(startTime, endTime);
        return repository.FindAvailableRoomsAsync(
            startTime.UtcDateTime, endTime.UtcDateTime, minimumCapacity, cancellationToken);
    }

    public Task<IReadOnlyList<BookingResponse>> GetScheduleAsync(
        int roomId, string? date, CancellationToken cancellationToken)
    {
        var viewerId = GetCurrentUserId();
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            throw new BusinessValidationException(ErrorKeys.BookingDateInvalid);
        }

        // All stored bookings start during opening hours, which also avoids ambiguous or skipped local midnights.
        var opensAtUtc = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(OpeningTime), OfficeTimeZone);
        var closesAtUtc = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(ClosingTime), OfficeTimeZone);
        return repository.GetScheduleAsync(roomId, opensAtUtc, closesAtUtc, viewerId, cancellationToken);
    }

    public Task<BookingResponse> CreateAsync(
        int roomId, string title, DateTimeOffset startTime, DateTimeOffset endTime, CancellationToken cancellationToken)
    {
        // Fail fast for anonymous callers. ApplicationDbContext stamps CreatedBy from the same user on save.
        EnsureAuthenticated();
        ValidateBookingTime(startTime, endTime);

        return repository.CreateIfAvailableAsync(new Booking
        {
            RoomId = roomId,
            Title = title.Trim(),
            StartTimeUtc = startTime.UtcDateTime,
            EndTimeUtc = endTime.UtcDateTime
        }, cancellationToken);
    }

    public async Task CancelAsync(int id, CancellationToken cancellationToken)
    {
        var ownerId = GetCurrentUserId();
        if (await repository.DeleteOwnedAsync(id, ownerId, cancellationToken))
        {
            return;
        }

        if (await repository.BookingExistsAsync(id, cancellationToken))
        {
            throw new ForbiddenException(ErrorKeys.BookingCancellationForbidden, "The current user did not create this booking.");
        }

        throw new NotFoundException(ErrorKeys.BookingNotFound);
    }

    private void ValidateBookingTime(DateTimeOffset startTime, DateTimeOffset endTime)
    {
        if (endTime <= startTime)
        {
            throw new BusinessValidationException(ErrorKeys.BookingEndBeforeStart);
        }

        if (startTime < clock.GetUtcNow())
        {
            throw new BusinessValidationException(ErrorKeys.BookingInPast);
        }

        var localStart = TimeZoneInfo.ConvertTime(startTime, OfficeTimeZone);
        var localEnd = TimeZoneInfo.ConvertTime(endTime, OfficeTimeZone);
        if (localStart.Date != localEnd.Date ||
            TimeOnly.FromDateTime(localStart.DateTime) < OpeningTime ||
            TimeOnly.FromDateTime(localEnd.DateTime) > ClosingTime)
        {
            throw new BusinessValidationException(ErrorKeys.BookingWorkingHours);
        }

        if (endTime - startTime > MaxDuration)
        {
            throw new BusinessValidationException(ErrorKeys.BookingTooLong);
        }
    }

    private void EnsureAuthenticated() => _ = GetCurrentUserId();

    private string GetCurrentUserId() => currentUser.Id ??
        throw new AuthenticationException(ErrorKeys.AuthenticationRequired, "A booking requires an authenticated user.");
}
