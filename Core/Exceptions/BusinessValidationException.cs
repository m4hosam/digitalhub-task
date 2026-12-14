namespace Core.Exceptions;

public sealed class BusinessValidationException(
    string code,
    string? message = null,
    Dictionary<string, string[]>? errors = null) : CustomException(code, message)
{
    public Dictionary<string, string[]>? Errors { get; } = errors;
}
