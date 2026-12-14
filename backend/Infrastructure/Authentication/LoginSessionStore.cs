using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

public sealed class LoginSessionStore(ApplicationDbContext database, TimeProvider clock)
{
    public async Task<string> StartAsync(
        ApplicationUser user, string? previousKey, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var key = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow().UtcDateTime;
        var previousHash = previousKey is null ? null : Hash(previousKey);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.LoginSessions
            .Where(session => session.ExpiresAtUtc <= now || session.KeyHash == previousHash)
            .ExecuteDeleteAsync(cancellationToken);
        database.LoginSessions.Add(new LoginSession
        {
            KeyHash = Hash(key),
            UserId = user.Id,
            SecurityStamp = user.SecurityStamp!,
            ExpiresAtUtc = expiresAt.UtcDateTime
        });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return key;
    }

    public Task<ApplicationUser?> FindUserAsync(string key, CancellationToken cancellationToken)
    {
        var hash = Hash(key);
        var now = clock.GetUtcNow().UtcDateTime;
        return database.LoginSessions.AsNoTracking()
            .Where(session => session.KeyHash == hash && session.ExpiresAtUtc > now &&
                session.SecurityStamp == session.User.SecurityStamp)
            .Select(session => session.User)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task RevokeAsync(string key, CancellationToken cancellationToken)
    {
        var hash = Hash(key);
        await database.LoginSessions.Where(session => session.KeyHash == hash).ExecuteDeleteAsync(cancellationToken);
    }

    private static string Hash(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
