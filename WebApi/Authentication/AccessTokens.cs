using Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace WebApi.Authentication;

public sealed class AccessTokens(
    IUserClaimsPrincipalFactory<ApplicationUser> principalFactory,
    IOptionsMonitor<BearerTokenOptions> options,
    TimeProvider timeProvider)
{
    public async Task<AuthResponse> IssueAsync(RefreshGrant grant)
    {
        const string Scheme = BearerTokenDefaults.AuthenticationScheme;
        var bearerOptions = options.Get(Scheme);
        var principal = await principalFactory.CreateAsync(grant.User);
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.Add(bearerOptions.BearerTokenExpiration);
        if (expiresAt > grant.ExpiresAtUtc)
        {
            expiresAt = grant.ExpiresAtUtc;
        }

        // Use the framework's access-ticket protector separately from its built-in JSON refresh response.
        var properties = new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = expiresAt };
        var ticket = new AuthenticationTicket(principal, properties, $"{Scheme}:AccessToken");
        var token = bearerOptions.BearerTokenProtector.Protect(ticket);
        var expiresIn = Math.Max(0, (long)Math.Ceiling((expiresAt - now).TotalSeconds));
        return new AuthResponse(token, "Bearer", expiresIn, UserProfile.FromUser(grant.User));
    }
}
