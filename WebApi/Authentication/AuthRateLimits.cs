using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace WebApi.Authentication;

internal static class AuthRateLimits
{
    internal const string Register = "auth-register";
    internal const string Login = "auth-login";
    internal const string Refresh = "auth-refresh";

    public static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        AddPolicy(options, Register, 5);
        AddPolicy(options, Login, 10);
        AddPolicy(options, Refresh, 30);
    }

    private static void AddPolicy(RateLimiterOptions options, string name, int permitLimit)
    {
        options.AddPolicy(name, context =>
        {
            var address = context.Connection.RemoteIpAddress;
            var key = (address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address)?.ToString() ?? "unknown";
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            });
        });
    }
}
