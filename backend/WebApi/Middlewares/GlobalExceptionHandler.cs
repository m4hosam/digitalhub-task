using Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using WebApi.Responses;

namespace WebApi.Middlewares;

internal static class GlobalExceptionHandler
{
    public static Task HandleAsync(HttpContext httpContext)
    {
        var exception = httpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        httpContext.Response.StatusCode = exception switch
        {
            BusinessValidationException => StatusCodes.Status400BadRequest,
            AuthenticationException => StatusCodes.Status401Unauthorized,
            ForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            PayloadTooLargeException => StatusCodes.Status413PayloadTooLarge,
            ExternalServiceException => StatusCodes.Status502BadGateway,
            ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => StatusCodes.Status500InternalServerError
        };

        return ApiErrorResponses.WriteAsync(httpContext, (exception as CustomException)?.Code,
            (exception as BusinessValidationException)?.Errors);
    }
}
