namespace Core.Exceptions;

public sealed class NotFoundException(string code, string? message = null) : CustomException(code, message);
