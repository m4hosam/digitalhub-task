using Core.Entities.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasData(
            new Room { Id = 1, Name = "Nile", Capacity = 4, Floor = 1 },
            new Room { Id = 2, Name = "Lotus", Capacity = 6, Floor = 1 },
            new Room { Id = 3, Name = "Palm", Capacity = 8, Floor = 2 },
            new Room { Id = 4, Name = "Cedar", Capacity = 12, Floor = 2 },
            new Room { Id = 5, Name = "Sycamore", Capacity = 16, Floor = 3 });
    }
}
