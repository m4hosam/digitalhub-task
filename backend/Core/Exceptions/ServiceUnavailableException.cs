namespace Core.Exceptions;

public sealed class ServiceUnavailableException(string code, string message, Exception? innerException = null)
    : CustomException(code, message, innerException);
