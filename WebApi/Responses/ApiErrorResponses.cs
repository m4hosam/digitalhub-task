using System.Diagnostics;
using System.Globalization;
using Core.Errors;
using Core.SharedModels.Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Net.Http.Headers;

namespace WebApi.Responses;

internal static class ApiErrorResponses
{
    public static void ConfigureModelBinding(MvcOptions options)
    {
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());

        var messages = options.ModelBindingMessageProvider;
        messages.SetMissingBindRequiredValueAccessor(_ => ErrorMessages.Required);
        messages.SetMissingKeyOrValueAccessor(() => ErrorMessages.Required);
        messages.SetMissingRequestBodyRequiredValueAccessor(() => ErrorMessages.RequestBodyRequired);
        messages.SetValueMustNotBeNullAccessor(_ => ErrorMessages.Required);
        messages.SetAttemptedValueIsInvalidAccessor((_, _) => ErrorMessages.InvalidValue);
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => ErrorMessages.InvalidValue);
        messages.SetUnknownValueIsInvalidAccessor(_ => ErrorMessages.InvalidValue);
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => ErrorMessages.InvalidValue);
    }

    public static IActionResult FromModelState(ActionContext context)
    {
        var details = new Dictionary<string, string[]>();
        foreach (var (field, entry) in context.ModelState)
        {
            if (entry is { Errors.Count: > 0 })
            {
                details[field] = entry.Errors.Select(error => string.IsNullOrEmpty(error.ErrorMessage)
                    ? ErrorMessages.InvalidValue
                    : error.ErrorMessage).ToArray();
            }
        }

        return new BadRequestObjectResult(
            Create(context.HttpContext, StatusCodes.Status400BadRequest, ErrorKeys.ValidationFailed, details));
    }

    public static Task WriteAsync(
        HttpContext context, string? messageKey = null, IReadOnlyDictionary<string, string[]>? details = null) =>
        context.Response.WriteAsJsonAsync(
            Create(context, context.Response.StatusCode, messageKey, details), context.RequestAborted);

    private static ApiResponse<object?> Create(
        HttpContext context, int status, string? messageKey, IReadOnlyDictionary<string, string[]>? details)
    {
        var defaultKey = GetStatusMessageKey(status);
        var key = messageKey ?? defaultKey;
        var translation = ErrorMessages.Find(key) ?? ErrorMessages.Find(defaultKey)!;

        context.Response.Headers.ContentLanguage = CultureInfo.CurrentUICulture.Name;
        context.Response.Headers.AppendCommaSeparatedValues(HeaderNames.Vary, HeaderNames.AcceptLanguage);

        return ApiResponse.Fail(new ErrorInfo(
            key, translation.MessageEn, translation.MessageAr,
            Activity.Current?.Id ?? context.TraceIdentifier, details));
    }

    private static string GetStatusMessageKey(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => ErrorKeys.AuthenticationRequired,
        StatusCodes.Status403Forbidden => ErrorKeys.Forbidden,
        StatusCodes.Status404NotFound => ErrorKeys.NotFound,
        StatusCodes.Status405MethodNotAllowed => ErrorKeys.MethodNotAllowed,
        StatusCodes.Status406NotAcceptable => ErrorKeys.NotAcceptable,
        StatusCodes.Status408RequestTimeout => ErrorKeys.RequestTimeout,
        StatusCodes.Status409Conflict => ErrorKeys.Conflict,
        StatusCodes.Status413PayloadTooLarge => ErrorKeys.PayloadTooLarge,
        StatusCodes.Status415UnsupportedMediaType => ErrorKeys.UnsupportedMediaType,
        StatusCodes.Status429TooManyRequests => ErrorKeys.TooManyRequests,
        StatusCodes.Status502BadGateway => ErrorKeys.ExternalServiceError,
        StatusCodes.Status503ServiceUnavailable => ErrorKeys.ServiceUnavailable,
        StatusCodes.Status504GatewayTimeout => ErrorKeys.GatewayTimeout,
        >= 500 => ErrorKeys.InternalError,
        _ => ErrorKeys.InvalidRequest
    };
}
