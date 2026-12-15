using Core.Entities.Bookings;
using Core.Models.Bookings;

namespace Core.Repositories;

public interface IBookingRepository
{
    Task<IReadOnlyList<RoomResponse>> ListRoomsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<RoomResponse>> FindAvailableRoomsAsync(
        DateTime startTimeUtc, DateTime endTimeUtc, int minimumCapacity, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingResponse>> GetScheduleAsync(
        int roomId, DateTime opensAtUtc, DateTime closesAtUtc, string viewerId, CancellationToken cancellationToken);
    Task<BookingResponse> CreateIfAvailableAsync(Booking booking, CancellationToken cancellationToken);
    Task<bool> DeleteOwnedAsync(int id, string ownerId, CancellationToken cancellationToken);
    Task<bool> BookingExistsAsync(int id, CancellationToken cancellationToken);
}
