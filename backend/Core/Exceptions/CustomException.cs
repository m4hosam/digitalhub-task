using Core.Errors;

namespace Core.Exceptions;

public abstract class CustomException(string code, string? message = null, Exception? innerException = null)
    : Exception(message ?? ErrorMessages.Find(code)?.MessageEn ?? code, innerException)
{
    public string Code { get; } = code;
}
