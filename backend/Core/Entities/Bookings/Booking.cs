namespace Core.Entities.Bookings;

public sealed class Booking : AuditedEntity<int>
{
    public const int MaxTitleLength = 200;

    public int RoomId { get; set; }
    public required string Title { get; set; }
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
}
