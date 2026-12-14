namespace Infrastructure.Authentication;

internal sealed class RefreshSession
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required ApplicationUser User { get; init; }
    public required string UserId { get; init; }
    public required string SecurityStamp { get; init; }
    public required DateTime ExpiresAtUtc { get; init; }
    public DateTime? RevokedAtUtc { get; set; }
    public List<RefreshToken> Tokens { get; } = [];
}

internal sealed class RefreshToken
{
    public required string Hash { get; init; }
    public Guid SessionId { get; init; }
    public RefreshSession Session { get; init; } = null!;
    public DateTime? ConsumedAtUtc { get; set; }
}
