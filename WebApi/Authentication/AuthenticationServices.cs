using Infrastructure.Authentication;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.Authentication;

internal static class AuthenticationServices
{
    public static void AddDigitalHubAuthentication(this IServiceCollection services)
    {
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager();
        services.Replace(ServiceDescriptor.Scoped<IPasswordValidator<ApplicationUser>, AccountPasswordValidator>());

        services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
            .AddBearerToken(options => options.BearerTokenExpiration = TimeSpan.FromMinutes(10));
        services.AddOptions<BearerTokenOptions>(BearerTokenDefaults.AuthenticationScheme)
            .Configure<TimeProvider>((options, clock) => options.TimeProvider = clock);
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddRateLimiter(AuthRateLimits.Configure);
        services.AddScoped<RefreshSessionStore>();
        services.AddScoped<AccountService>();
        services.AddScoped<AccessTokens>();
        services.AddSingleton<LoginPasswordProbe>();
    }
}
