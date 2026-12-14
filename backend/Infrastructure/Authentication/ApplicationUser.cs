using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Authentication;

public sealed class ApplicationUser : IdentityUser
{
    public const int MaxDisplayNameLength = 100;

    public required string DisplayName { get; set; }
}
