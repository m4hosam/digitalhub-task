using Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;

namespace WebApi.Authentication;

internal sealed class AccountPasswordValidator : IPasswordValidator<ApplicationUser>
{
    internal const int MinLength = 15;
    internal const int MaxLength = 128;

    public Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var result = password is { Length: >= MinLength and <= MaxLength }
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordLength",
                Description = $"The password must be {MinLength}–{MaxLength} characters long."
            });
        return Task.FromResult(result);
    }
}
