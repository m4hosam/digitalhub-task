namespace Core.Entities.Rooms;

public sealed class Room
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public int Capacity { get; init; }
    public int Floor { get; init; }
}
