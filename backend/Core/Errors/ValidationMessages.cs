namespace Core.Errors;

public static class ValidationMessages
{
    // DataAnnotations and MVC ModelState carry messages as strings. Pass both
    // templates through the normal formatting step, then unpack them for the API.
    private const char Separator = '\u001f';

    public static string Required => Pack(nameof(Required));
    public static string Range => Pack(nameof(Range));
    public static string MaxLength => Pack(nameof(MaxLength));
    public static string Length => Pack(nameof(Length));
    public static string UsernameFormat => Pack(nameof(UsernameFormat));
    public static string SortDirection => Pack(nameof(SortDirection));
    public static string PageOffset => Pack(nameof(PageOffset));
    public static string InvalidValue => Pack(nameof(InvalidValue));
    public static string BookingTimestamp => Pack(nameof(BookingTimestamp));
    public static string RequestBodyRequired => Pack(nameof(RequestBodyRequired));

    public static ErrorTranslation GetTranslations(string? message)
    {
        if (message is not null && message.StartsWith(Separator))
        {
            var separator = message.IndexOf(Separator, 1);
            if (separator > 1 && separator < message.Length - 1)
            {
                return new ErrorTranslation(message[1..separator], message[(separator + 1)..]);
            }
        }

        return ErrorMessages.Find(nameof(InvalidValue))!;
    }

    private static string Pack(string key)
    {
        var translation = ErrorMessages.Find(key)!;
        return $"{Separator}{translation.MessageEn}{Separator}{translation.MessageAr}";
    }
}
