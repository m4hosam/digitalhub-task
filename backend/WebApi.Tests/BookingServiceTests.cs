using System.Globalization;
using Core.Auditing;
using Core.Entities.Bookings;
using Core.Errors;
using Core.Exceptions;
using Core.Models.Bookings;
using Core.Repositories;
using Services.Bookings;
using Xunit;

namespace WebApi.Tests;

public sealed class BookingServiceTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 6, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2027-06-01T08:00:00+03:00", "2027-06-01T08:00:00+03:00", ErrorKeys.BookingEndBeforeStart)]
    [InlineData("2027-01-09T08:00:00+02:00", "2027-01-09T09:00:00+02:00", ErrorKeys.BookingInPast)]
    [InlineData("2027-01-11T07:59:00+02:00", "2027-01-11T09:00:00+02:00", ErrorKeys.BookingWorkingHours)]
    [InlineData("2027-06-01T07:59:00+03:00", "2027-06-01T09:00:00+03:00", ErrorKeys.BookingWorkingHours)]
    [InlineData("2027-06-01T19:00:00+03:00", "2027-06-01T20:01:00+03:00", ErrorKeys.BookingWorkingHours)]
    [InlineData("2027-06-01T19:00:00+03:00", "2027-06-02T08:00:00+03:00", ErrorKeys.BookingWorkingHours)]
    [InlineData("2027-06-01T08:00:00+03:00", "2027-06-01T12:01:00+03:00", ErrorKeys.BookingTooLong)]
    public async Task RejectsInvalidSlotsBeforeQueryingTheRepository(string start, string end, string expectedCode)
    {
        var repository = new AvailabilityRepository();
        var service = new BookingService(repository, new SignedInUser(), new TestClock(Now));

        var error = await Assert.ThrowsAsync<BusinessValidationException>(() => service.FindAvailableRoomsAsync(
            DateTimeOffset.Parse(start, CultureInfo.InvariantCulture),
            DateTimeOffset.Parse(end, CultureInfo.InvariantCulture),
            4,
            CancellationToken.None));

        Assert.Equal(expectedCode, error.Code);
        Assert.Null(repository.Query);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(6, 3)]
    public async Task QueriesInUtcForFourHourSlotsStartingAtCairoOpening(int month, int cairoOffsetHours)
    {
        var repository = new AvailabilityRepository();
        var service = new BookingService(repository, new SignedInUser(), new TestClock(Now));
        var start = new DateTimeOffset(2027, month, 11, 8, 0, 0, TimeSpan.FromHours(cairoOffsetHours));
        var end = start.AddHours(4);

        await service.FindAvailableRoomsAsync(start, end, 4, CancellationToken.None);

        Assert.Equal((start.UtcDateTime, end.UtcDateTime, 4), repository.Query);
    }

    private sealed class SignedInUser : ICurrentUser
    {
        public string Id => "booking-test-user";
    }

    private sealed class AvailabilityRepository : IBookingRepository
    {
        public (DateTime StartUtc, DateTime EndUtc, int MinimumCapacity)? Query { get; private set; }

        public Task<IReadOnlyList<RoomResponse>> FindAvailableRoomsAsync(
            DateTime startTimeUtc, DateTime endTimeUtc, int minimumCapacity, CancellationToken cancellationToken)
        {
            Query = (startTimeUtc, endTimeUtc, minimumCapacity);
            return Task.FromResult<IReadOnlyList<RoomResponse>>([]);
        }

        public Task<IReadOnlyList<RoomResponse>> ListRoomsAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<BookingResponse>> GetScheduleAsync(
            int roomId, DateTime opensAtUtc, DateTime closesAtUtc, string viewerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<BookingResponse> CreateIfAvailableAsync(Booking booking, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> DeleteOwnedAsync(int id, string ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> BookingExistsAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
