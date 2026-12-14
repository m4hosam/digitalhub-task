using System.Text.Json.Serialization;
using Core.Errors;

namespace Core.SharedModels.Response;

public sealed record ErrorInfo(
    [property: JsonPropertyName("messageKey")] string MessageKey,
    [property: JsonPropertyName("messageEn")] string MessageEn,
    [property: JsonPropertyName("messageAr")] string MessageAr,
    [property: JsonPropertyName("traceId")] string TraceId,
    [property: JsonPropertyName("details"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, ErrorTranslation[]>? Details = null);
