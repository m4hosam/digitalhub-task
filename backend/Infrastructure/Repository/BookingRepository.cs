using Core.Entities.Bookings;
using Core.Errors;
using Core.Exceptions;
using Core.Models.Bookings;
using Core.Repositories;
using Infrastructure.Persistence.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

internal sealed class BookingRepository(ApplicationDbContext database) : IBookingRepository
{
    private const int SqliteBusy = 5;
    private const int SqliteLocked = 6;

    public async Task<IReadOnlyList<RoomResponse>> ListRoomsAsync(CancellationToken cancellationToken) =>
        await ProjectRooms(database.Rooms).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RoomResponse>> FindAvailableRoomsAsync(
        DateTime startTimeUtc, DateTime endTimeUtc, int minimumCapacity, CancellationToken cancellationToken)
    {
        var overlaps = OverlappingBookings(startTimeUtc, endTimeUtc);
        var availableRooms = database.Rooms.Where(room => room.Capacity >= minimumCapacity &&
            !overlaps.Any(booking => booking.RoomId == room.Id));

        return await ProjectRooms(availableRooms).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetScheduleAsync(
        int roomId, DateTime opensAtUtc, DateTime closesAtUtc, string viewerId, CancellationToken cancellationToken)
    {
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        var dailyBookings = database.Bookings.AsNoTracking()
            .Where(booking => booking.RoomId == roomId &&
                booking.StartTimeUtc >= opensAtUtc && booking.StartTimeUtc < closesAtUtc);

        return await Project(dailyBookings, viewerId).ToListAsync(cancellationToken);
    }

    public async Task<BookingResponse> CreateIfAvailableAsync(Booking booking, CancellationToken cancellationToken)
    {
        await database.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = (SqliteConnection)database.Database.GetDbConnection();
            // Acquire SQLite's write reservation before checking availability, including across API instances.
            await using var sqliteTransaction = connection.BeginTransaction(deferred: false);
            await using var transaction = await database.Database.UseTransactionAsync(sqliteTransaction, cancellationToken);

            await EnsureRoomExistsAsync(booking.RoomId, cancellationToken);
            var overlaps = await OverlappingBookings(booking.StartTimeUtc, booking.EndTimeUtc)
                .AnyAsync(existing => existing.RoomId == booking.RoomId, cancellationToken);
            if (overlaps)
            {
                throw new ConflictException(ErrorKeys.BookingOverlap);
            }

            database.Bookings.Add(booking);
            await database.SaveChangesAsync(cancellationToken);
            var created = await Project(database.Bookings.Where(item => item.Id == booking.Id), booking.CreatedBy!)
                .SingleAsync(cancellationToken);
            await transaction!.CommitAsync(cancellationToken);
            return created;
        }
        catch (Exception exception) when (IsSqliteLockError(exception))
        {
            throw new ServiceUnavailableException(ErrorKeys.ServiceUnavailable,
                "SQLite could not acquire a write lock for the booking.", exception);
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }

    public async Task<bool> DeleteOwnedAsync(int id, string ownerId, CancellationToken cancellationToken) =>
        await database.Bookings.Where(booking => booking.Id == id && booking.CreatedBy == ownerId)
            .ExecuteDeleteAsync(cancellationToken) == 1;

    public Task<bool> BookingExistsAsync(int id, CancellationToken cancellationToken) =>
        database.Bookings.AnyAsync(booking => booking.Id == id, cancellationToken);

    // EF Core wraps errors raised by SaveChanges in DbUpdateException; queries throw SqliteException directly.
    private static bool IsSqliteLockError(Exception exception) =>
        (exception is DbUpdateException ? exception.InnerException : exception)
            is SqliteException { SqliteErrorCode: SqliteBusy or SqliteLocked };

    private IQueryable<Booking> OverlappingBookings(DateTime startTimeUtc, DateTime endTimeUtc) =>
        database.Bookings.Where(booking => booking.StartTimeUtc < endTimeUtc && booking.EndTimeUtc > startTimeUtc);

    private static IQueryable<RoomResponse> ProjectRooms(IQueryable<Room> rooms) =>
        rooms.OrderBy(room => room.Id)
            .Select(room => new RoomResponse(room.Id, room.Name, room.Capacity, room.Floor));

    private async Task EnsureRoomExistsAsync(int roomId, CancellationToken cancellationToken)
    {
        if (!await database.Rooms.AnyAsync(room => room.Id == roomId, cancellationToken))
        {
            throw new NotFoundException(ErrorKeys.RoomNotFound);
        }
    }

    private IQueryable<BookingResponse> Project(IQueryable<Booking> bookings, string viewerId) =>
        from booking in bookings
        join user in database.Users on booking.CreatedBy equals user.Id
        orderby booking.StartTimeUtc, booking.Id
        select new BookingResponse(booking.Id, booking.RoomId, booking.Title, user.DisplayName,
            booking.StartTimeUtc, booking.EndTimeUtc, booking.CreatedAtUtc, booking.CreatedBy == viewerId);
}
