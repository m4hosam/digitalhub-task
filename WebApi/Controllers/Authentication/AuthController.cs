using System.Security.Claims;
using Core.Auditing;
using Core.SharedModels.Response;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApi.Authentication;

namespace WebApi.Controllers.Authentication;

[ApiController]
[Route(AuthRequestSecurity.Route)]
[RequestSizeLimit(8192)]
public sealed class AuthController(
    AccountService accounts, LoginSessionStore sessions, ICurrentUser currentUser, TimeProvider clock)
    : ControllerBase
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    [AllowAnonymous]
    [HttpGet("csrf")]
    [ProducesResponseType<ApiResponse<CsrfTokenResponse>>(StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<CsrfTokenResponse>> GetCsrf([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(ApiResponse<CsrfTokenResponse>.Success(new CsrfTokenResponse(tokens.RequestToken!)));
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting(AuthRateLimits.Register)]
    [ProducesResponseType<ApiResponse<UserProfile>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserProfile>>> RegisterAsync(RegisterRequest request)
    {
        var profile = await accounts.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<UserProfile>.Success(profile));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(AuthRateLimits.Login)]
    [ProducesResponseType<ApiResponse<UserProfile>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<UserProfile>>> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await accounts.VerifyPasswordAsync(request);
        var now = clock.GetUtcNow();
        var expiresAt = now.Add(SessionLifetime);
        var key = await sessions.StartAsync(user, User.FindFirstValue(SessionCookieEvents.SessionKeyClaim), expiresAt,
            cancellationToken);

        // The protected cookie holds only a random handle. User identity is resolved from SQLite on each request.
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(SessionCookieEvents.SessionKeyClaim, key)], CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(principal, new AuthenticationProperties
        {
            IsPersistent = true,
            IssuedUtc = now,
            ExpiresUtc = expiresAt
        });
        return Ok(ApiResponse<UserProfile>.Success(UserProfile.FromUser(user)));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> LogoutAsync(CancellationToken cancellationToken)
    {
        if (User.FindFirstValue(SessionCookieEvents.SessionKeyClaim) is { } key)
        {
            await sessions.RevokeAsync(key, cancellationToken);
        }

        await HttpContext.SignOutAsync();
        return Ok(ApiResponse<object?>.Success(null));
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<ApiResponse<UserProfile>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<UserProfile>>> MeAsync()
    {
        if (currentUser.Id is not { } id || await accounts.FindProfileAsync(id) is not { } user)
        {
            return Challenge();
        }

        return Ok(ApiResponse<UserProfile>.Success(user));
    }
}
