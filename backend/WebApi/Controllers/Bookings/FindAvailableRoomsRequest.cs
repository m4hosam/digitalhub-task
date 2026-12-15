using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Core.Errors;

namespace WebApi.Controllers.Bookings;

public sealed class FindAvailableRoomsRequest
{
    private static readonly string[] TimestampFormats =
    [
        "yyyy-MM-dd'T'HH:mm'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mmzzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"
    ];

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    public required string StartTime { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    public required string EndTime { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Range))]
    public int? MinimumCapacity { get; init; }

    internal static bool TryParseTimestamp(string input, out DateTimeOffset value) =>
        DateTimeOffset.TryParseExact(input, TimestampFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out value);
}
