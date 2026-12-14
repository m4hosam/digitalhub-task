namespace Core.Models.Bookings;

public sealed record RoomResponse(int Id, string Name, int Capacity, int Floor);

public sealed record BookingResponse(
    int Id,
    int RoomId,
    string Title,
    string BookedBy,
    DateTime StartTime,
    DateTime EndTime,
    DateTime CreatedAt,
    bool CanCancel);
