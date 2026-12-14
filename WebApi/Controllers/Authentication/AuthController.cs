using Core.Auditing;
using Core.SharedModels.Response;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApi.Authentication;

namespace WebApi.Controllers.Authentication;

[ApiController]
[Route(AuthRequestSecurity.Route)]
[RequestSizeLimit(8192)]
public sealed class AuthController(
    AccountService accounts, AccessTokens accessTokens, RefreshSessionStore sessions, ICurrentUser currentUser)
    : ControllerBase
{
    private const string RefreshCookieName = "__Host-DigitalHub-Refresh";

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
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await accounts.VerifyPasswordAsync(request);
        var grant = await sessions.StartAsync(user, cancellationToken);
        return await IssueSessionAsync(grant);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting(AuthRateLimits.Refresh)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> RefreshAsync(CancellationToken cancellationToken)
    {
        var grant = await sessions.RotateAsync(Request.Cookies[RefreshCookieName], cancellationToken);
        if (grant is null)
        {
            Response.Cookies.Delete(RefreshCookieName, CreateCookieOptions());
            return Unauthorized();
        }

        return await IssueSessionAsync(grant);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object?>>> LogoutAsync(CancellationToken cancellationToken)
    {
        await sessions.RevokeAsync(Request.Cookies[RefreshCookieName], cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, CreateCookieOptions());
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

    private async Task<ActionResult<ApiResponse<AuthResponse>>> IssueSessionAsync(RefreshGrant grant)
    {
        var response = await accessTokens.IssueAsync(grant);
        var cookieOptions = CreateCookieOptions();
        cookieOptions.Expires = grant.ExpiresAtUtc;
        Response.Cookies.Append(RefreshCookieName, grant.Token, cookieOptions);
        return Ok(ApiResponse<AuthResponse>.Success(response));
    }

    private static CookieOptions CreateCookieOptions() => new()
    {
        Secure = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Path = "/"
    };
}
