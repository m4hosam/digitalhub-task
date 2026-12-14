using Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

internal sealed class RefreshSessionConfiguration : IEntityTypeConfiguration<RefreshSession>
{
    public void Configure(EntityTypeBuilder<RefreshSession> builder)
    {
        builder.HasIndex(session => session.ExpiresAtUtc);
        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId);
        builder.HasMany(session => session.Tokens)
            .WithOne(token => token.Session)
            .HasForeignKey(token => token.SessionId);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(token => token.Hash);
        builder.Property(token => token.Hash).HasMaxLength(64).ValueGeneratedNever();
    }
}
