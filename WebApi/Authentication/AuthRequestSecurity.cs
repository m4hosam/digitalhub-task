using Core.Errors;
using Microsoft.Net.Http.Headers;
using WebApi.Responses;

namespace WebApi.Authentication;

internal sealed class AuthRequestSecurity(RequestDelegate next, string[] trustedOrigins)
{
    internal const string Route = "api/auth";
    internal const string RequiredHeader = "X-DigitalHub-Auth";
    internal const string HeaderValue = "1";

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });

        var request = context.Request;
        if (!request.IsHttps)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ApiErrorResponses.WriteAsync(context, ErrorKeys.HttpsRequired);
            return;
        }

        if (HttpMethods.IsPost(request.Method) &&
            (!request.Headers.TryGetValue(RequiredHeader, out var header) || header.Count != 1 ||
             header[0] != HeaderValue || !IsTrustedOrigin(request)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ApiErrorResponses.WriteAsync(context, ErrorKeys.Forbidden);
            return;
        }

        await next(context);
    }

    private bool IsTrustedOrigin(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(HeaderNames.Origin, out var origin))
        {
            return true;
        }

        return origin.Count == 1 &&
            (string.Equals(origin[0], $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase) ||
             trustedOrigins.Contains(origin[0], StringComparer.OrdinalIgnoreCase));
    }
}
