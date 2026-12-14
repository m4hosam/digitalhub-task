using Core.Errors;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Net.Http.Headers;
using WebApi.Responses;

namespace WebApi.Authentication;

internal sealed class CsrfProtection(RequestDelegate next, string[] trustedOrigins)
{
    internal const string HeaderName = "X-XSRF-TOKEN";

    internal static bool RequiresToken(string method) =>
        !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (context.GetEndpoint() is not null && RequiresToken(context.Request.Method))
        {
            if (!IsTrustedOrigin(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ApiErrorResponses.WriteAsync(context);
                return;
            }

            if (context.Request.Headers[HeaderName].Count != 1 || !await antiforgery.IsRequestValidAsync(context))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ApiErrorResponses.WriteAsync(context, ErrorKeys.InvalidCsrfToken);
                return;
            }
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
