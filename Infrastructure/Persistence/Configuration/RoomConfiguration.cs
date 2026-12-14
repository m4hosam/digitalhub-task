using Core.Entities.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(room => room.Name).HasMaxLength(100);
        builder.HasData(
            new Room { Id = 1, Name = "Atlas", Capacity = 4, Floor = 1 },
            new Room { Id = 2, Name = "Cedar", Capacity = 6, Floor = 1 },
            new Room { Id = 3, Name = "Nile", Capacity = 8, Floor = 2 },
            new Room { Id = 4, Name = "Lotus", Capacity = 10, Floor = 2 },
            new Room { Id = 5, Name = "Horizon", Capacity = 14, Floor = 3 });
    }
}
