namespace Core.Exceptions;

public sealed class ConflictException(string code, string? message = null, Exception? innerException = null)
    : CustomException(code, message, innerException);
