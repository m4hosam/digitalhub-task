using System.Text.Json.Serialization;

namespace Core.SharedModels.Response;

public sealed record ErrorInfo(
    [property: JsonPropertyName("messageKey")] string MessageKey,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("traceId")] string TraceId,
    [property: JsonPropertyName("details"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Details = null);
