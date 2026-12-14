namespace Core.Exceptions;

public sealed class PayloadTooLargeException(string code, string message) : CustomException(code, message);
