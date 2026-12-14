using Core.Errors;

namespace Core.Exceptions;

public sealed class BusinessValidationException(
    string code,
    string? message = null,
    IReadOnlyDictionary<string, ErrorTranslation[]>? errors = null) : CustomException(code, message)
{
    public IReadOnlyDictionary<string, ErrorTranslation[]>? Errors { get; } = errors;
}
