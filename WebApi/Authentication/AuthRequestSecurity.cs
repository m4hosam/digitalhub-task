using Core.Errors;
using WebApi.Responses;

namespace WebApi.Authentication;

internal sealed class AuthRequestSecurity(RequestDelegate next)
{
    internal const string Route = "api/auth";
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments($"/{Route}"))
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });
        }

        var request = context.Request;
        if (!request.IsHttps)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ApiErrorResponses.WriteAsync(context, ErrorKeys.HttpsRequired);
            return;
        }

        await next(context);
    }
}
