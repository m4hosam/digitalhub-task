namespace Core.Exceptions;

public sealed class ForbiddenException(string code, string message) : CustomException(code, message);
