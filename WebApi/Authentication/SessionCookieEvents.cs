using System.Security.Claims;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace WebApi.Authentication;

internal sealed class SessionCookieEvents(
    LoginSessionStore sessions, IUserClaimsPrincipalFactory<ApplicationUser> principalFactory)
    : CookieAuthenticationEvents
{
    internal const string CookieName = "__Host-DigitalHub-Session";
    internal const string SessionKeyClaim = "digitalhub:session";

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var key = context.Principal?.FindFirstValue(SessionKeyClaim);
        if (key is null || await sessions.FindUserAsync(key, context.HttpContext.RequestAborted) is not { } user)
        {
            context.RejectPrincipal();
            return;
        }

        var principal = await principalFactory.CreateAsync(user);
        principal.Identities.First().AddClaim(new Claim(SessionKeyClaim, key));
        context.ReplacePrincipal(principal);
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
