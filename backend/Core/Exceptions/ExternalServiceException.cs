namespace Core.Exceptions;

public sealed class ExternalServiceException(string code, string message, Exception? innerException = null)
    : CustomException(code, message, innerException);
