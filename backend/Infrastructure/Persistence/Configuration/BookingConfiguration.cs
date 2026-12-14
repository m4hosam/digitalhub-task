using Core.Entities.Bookings;
using Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(booking => booking.Title).HasMaxLength(Booking.MaxTitleLength);
        builder.HasIndex(booking => new { booking.RoomId, booking.StartTimeUtc });
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(booking => booking.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(booking => booking.CreatedBy)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
