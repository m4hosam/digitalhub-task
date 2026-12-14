using System.Security.Cryptography;
using Core.Errors;
using Core.Exceptions;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace WebApi.Authentication;

public sealed class AccountService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    LoginPasswordProbe passwordProbe)
{
    public async Task<UserProfile> RegisterAsync(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Username,
            DisplayName = request.DisplayName.Trim()
        };

        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException
                   { SqliteExtendedErrorCode: 2067 })
        {
            // Identity checks normalized usernames before inserting. The database index covers concurrent inserts.
            throw new ConflictException(ErrorKeys.UsernameTaken, innerException: exception);
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            throw new ConflictException(ErrorKeys.UsernameTaken);
        }

        if (!result.Succeeded)
        {
            throw new BusinessValidationException(ErrorKeys.ValidationFailed);
        }

        return UserProfile.FromUser(user);
    }

    public async Task<ApplicationUser> VerifyPasswordAsync(LoginRequest request)
    {
        var user = await users.FindByNameAsync(request.Username);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            passwordProbe.Verify(request.Password);
        }
        else if ((await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
        {
            return user;
        }

        throw new AuthenticationException(ErrorKeys.InvalidCredentials, "Credentials were rejected.");
    }

    public async Task<UserProfile?> FindProfileAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        return user is null ? null : UserProfile.FromUser(user);
    }
}

public sealed class LoginPasswordProbe
{
    private readonly PasswordHasher<ApplicationUser> hasher;
    private readonly ApplicationUser user = new() { DisplayName = string.Empty };
    private readonly string hash;

    public LoginPasswordProbe(IOptions<PasswordHasherOptions> options)
    {
        hasher = new PasswordHasher<ApplicationUser>(options);
        hash = hasher.HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    // Perform comparable password-hash work when the account is missing or already locked.
    public void Verify(string password) => hasher.VerifyHashedPassword(user, hash, password);
}
