namespace Core.Entities.Bookings;

public sealed class Room
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Capacity { get; set; }
    public int Floor { get; set; }
}
