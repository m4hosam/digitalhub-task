using System.Text.Json.Serialization;

namespace Core.SharedModels.Response;

public sealed record ApiResponse<T>(
    [property: JsonPropertyName("data"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] T Data,
    [property: JsonPropertyName("error"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] ErrorInfo? Error)
{
    public static ApiResponse<T> Success(T data) => new(data, null);
}

public static class ApiResponse
{
    public static ApiResponse<object?> Fail(ErrorInfo error) => new(null, error);
}
