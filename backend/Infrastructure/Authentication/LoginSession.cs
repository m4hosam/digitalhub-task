namespace Infrastructure.Authentication;

internal sealed class LoginSession
{
    public required string KeyHash { get; init; }
    public required string UserId { get; init; }
    public ApplicationUser User { get; init; } = null!;
    public required string SecurityStamp { get; init; }
    public required DateTime ExpiresAtUtc { get; init; }
}
