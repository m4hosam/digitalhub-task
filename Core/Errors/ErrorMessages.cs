using System.Globalization;
using System.Resources;

namespace Core.Errors;

public static class ErrorMessages
{
    private static readonly ResourceManager Resources = new(typeof(ErrorMessages));

    public static string Required => Get(nameof(Required))!;
    public static string Range => Get(nameof(Range))!;
    public static string MaxLength => Get(nameof(MaxLength))!;
    public static string SortDirection => Get(nameof(SortDirection))!;
    public static string PageOffset => Get(nameof(PageOffset))!;
    public static string InvalidValue => Get(nameof(InvalidValue))!;
    public static string RequestBodyRequired => Get(nameof(RequestBodyRequired))!;

    public static string? Get(string messageKey, CultureInfo? culture = null) =>
        Resources.GetString(messageKey, culture);
}
