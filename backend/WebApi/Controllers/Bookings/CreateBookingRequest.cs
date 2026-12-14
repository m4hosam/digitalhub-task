using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Core.Entities.Bookings;
using Core.Errors;

namespace WebApi.Controllers.Bookings;

public sealed class CreateBookingRequest
{
    [Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Range))]
    public int RoomId { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(Booking.MaxTitleLength, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.MaxLength))]
    public required string Title { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [JsonConverter(typeof(BookingTimeConverter))]
    public DateTimeOffset? StartTime { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [JsonConverter(typeof(BookingTimeConverter))]
    public DateTimeOffset? EndTime { get; init; }
}

internal sealed class BookingTimeConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            // The built-in parser also accepts timestamps without offsets and interprets them in the host time zone.
            var input = reader.GetString().AsSpan();
            var hasOffset = input.EndsWith("Z", StringComparison.Ordinal) ||
                (input.Length >= 6 && input[^6] is '+' or '-' && input[^3] == ':');
            if (hasOffset && reader.TryGetDateTimeOffset(out var value))
            {
                return value;
            }
        }

        throw new JsonException("Supply an ISO 8601 timestamp with Z or a numeric UTC offset.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
