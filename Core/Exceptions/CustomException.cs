using System.Globalization;
using Core.Errors;

namespace Core.Exceptions;

public abstract class CustomException(string code, string? message = null, Exception? innerException = null)
    : Exception(message ?? ErrorMessages.Get(code, CultureInfo.InvariantCulture) ?? code, innerException)
{
    public string Code { get; } = code;
}
