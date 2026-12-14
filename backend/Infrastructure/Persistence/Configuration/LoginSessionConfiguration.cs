using Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

internal sealed class LoginSessionConfiguration : IEntityTypeConfiguration<LoginSession>
{
    public void Configure(EntityTypeBuilder<LoginSession> builder)
    {
        builder.HasKey(session => session.KeyHash);
        builder.Property(session => session.KeyHash).HasMaxLength(64).ValueGeneratedNever();
        builder.HasIndex(session => session.ExpiresAtUtc);
        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId);
    }
}
