using Infrastructure.Authentication;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Authentication;

internal static class DevelopmentAccounts
{
    public static async Task InitializeAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await database.Database.MigrateAsync();

        var alicePassword = app.Configuration["Auth:SeedUsers:AlicePassword"];
        var bobPassword = app.Configuration["Auth:SeedUsers:BobPassword"];
        if (string.IsNullOrEmpty(alicePassword) && string.IsNullOrEmpty(bobPassword))
        {
            return;
        }

        if (alicePassword is not { Length: >= AccountPasswordValidator.MinLength and <= AccountPasswordValidator.MaxLength } ||
            bobPassword is not { Length: >= AccountPasswordValidator.MinLength and <= AccountPasswordValidator.MaxLength })
        {
            throw new InvalidOperationException("Configure both development seed passwords with 15–128 characters each.");
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var transaction = await database.Database.BeginTransactionAsync();
        await EnsureAccountAsync(users, "demo.alice", "Demo Alice", alicePassword);
        await EnsureAccountAsync(users, "demo.bob", "Demo Bob", bobPassword);
        await transaction.CommitAsync();
    }

    private static async Task EnsureAccountAsync(
        UserManager<ApplicationUser> users, string username, string displayName, string password)
    {
        if (await users.FindByNameAsync(username) is not null)
        {
            return;
        }

        var result = await users.CreateAsync(
            new ApplicationUser { UserName = username, DisplayName = displayName }, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Could not create development account '{username}'.");
        }
    }
}
