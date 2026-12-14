using System.Buffers.Text;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

public sealed class RefreshSessionStore(ApplicationDbContext database, TimeProvider timeProvider)
{
    private const int TokenLength = 43;
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    public async Task<RefreshGrant> StartAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var session = new RefreshSession
        {
            User = user,
            UserId = user.Id,
            SecurityStamp = user.SecurityStamp!,
            ExpiresAtUtc = now.Add(SessionLifetime)
        };

        // Keep consumed tokens available to detect reuse until their session expires.
        await database.RefreshSessions.Where(session => session.ExpiresAtUtc <= now)
            .ExecuteDeleteAsync(cancellationToken);

        var token = AddToken(session);
        database.RefreshSessions.Add(session);
        await database.SaveChangesAsync(cancellationToken);
        return new RefreshGrant(user, token, session.ExpiresAtUtc);
    }

    public async Task<RefreshGrant?> RotateAsync(string? token, CancellationToken cancellationToken)
    {
        if (token is not { Length: TokenLength })
        {
            return null;
        }

        // SQLite's serializable transaction acquires the write lock before reading token state.
        await using var transaction = await database.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var hash = Hash(token);
        var entry = await database.RefreshTokens.Include(entry => entry.Session).ThenInclude(session => session.User)
            .SingleOrDefaultAsync(entry => entry.Hash == hash, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (entry?.Session is not { RevokedAtUtc: null } session || session.ExpiresAtUtc <= now)
        {
            return null;
        }

        if (entry.ConsumedAtUtc is not null || session.SecurityStamp != session.User.SecurityStamp)
        {
            session.RevokedAtUtc = now;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        entry.ConsumedAtUtc = now;
        var replacement = AddToken(session);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new RefreshGrant(session.User, replacement, session.ExpiresAtUtc);
    }

    public async Task RevokeAsync(string? token, CancellationToken cancellationToken)
    {
        if (token is not { Length: TokenLength })
        {
            return;
        }

        var hash = Hash(token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        await database.RefreshSessions
            .Where(session => session.RevokedAtUtc == null && session.Tokens.Any(entry => entry.Hash == hash))
            .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
    }

    private static string AddToken(RefreshSession session)
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        session.Tokens.Add(new RefreshToken { Hash = Hash(token) });
        return token;
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed class RefreshGrant(ApplicationUser user, string token, DateTime expiresAtUtc)
{
    public ApplicationUser User { get; } = user;
    public string Token { get; } = token;
    public DateTime ExpiresAtUtc { get; } = expiresAtUtc;
}
