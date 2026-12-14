namespace Core.Exceptions;

public sealed class AuthenticationException(string code, string message) : CustomException(code, message);
