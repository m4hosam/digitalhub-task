using System.ComponentModel.DataAnnotations;
using Core.Errors;
using Infrastructure.Authentication;

namespace WebApi.Authentication;

public sealed class RegisterRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [RegularExpression(@"\A[A-Za-z0-9][A-Za-z0-9._-]{2,31}\z",
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UsernameFormat))]
    public required string Username { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(ApplicationUser.MaxDisplayNameLength,
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.MaxLength))]
    public required string DisplayName { get; init; }

    [Required(AllowEmptyStrings = true,
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(AccountPasswordValidator.MaxLength, MinimumLength = AccountPasswordValidator.MinLength,
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Length))]
    public required string Password { get; init; }
}

public sealed class LoginRequest
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(32, ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.MaxLength))]
    public required string Username { get; init; }

    [Required(AllowEmptyStrings = true,
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(AccountPasswordValidator.MaxLength, MinimumLength = 1,
        ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.Length))]
    public required string Password { get; init; }
}

public sealed record UserProfile(string Id, string Username, string DisplayName)
{
    internal static UserProfile FromUser(ApplicationUser user) => new(user.Id, user.UserName!, user.DisplayName);
}

public sealed record AuthResponse(string AccessToken, string TokenType, long ExpiresIn, UserProfile User);
