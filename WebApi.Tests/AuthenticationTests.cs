using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApi.Controllers.Authentication;
using Xunit;

namespace WebApi.Tests;

public sealed class AuthenticationTests
{
    private const string Password = " a long test passphrase ";
    private const string CookieName = "__Host-DigitalHub-Refresh";
    private const string RequestHeader = "X-DigitalHub-Auth";

    [Fact]
    public async Task RegistrationAndLoginUseTheSameIdAndEnforceAccessTokenExpiry()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();

        await ExpectErrorAsync(await RegisterAsync(client, "-bad"), HttpStatusCode.BadRequest, "validation_failed");
        await ExpectErrorAsync(await RegisterAsync(client, "legal.name", "short"), HttpStatusCode.BadRequest, "validation_failed");
        var profile = await ReadDataAsync(await RegisterAsync(client, "Legal.Name"), HttpStatusCode.Created);
        var profileId = profile.GetProperty("id").GetString();
        Assert.False(string.IsNullOrWhiteSpace(profileId));
        await ExpectErrorAsync(await RegisterAsync(client, "legal.name"), HttpStatusCode.Conflict, "username_taken");

        await ExpectErrorAsync(await LoginAsync(client, "legal.name", Password.Trim()),
            HttpStatusCode.Unauthorized, "invalid_credentials");
        var session = await ReadSessionAsync(await LoginAsync(client, "legal.name"));
        Assert.Equal(profileId, session.UserId);
        Assert.Equal(profileId, (await ReadDataAsync(await MeAsync(client, session.AccessToken))).GetProperty("id").GetString());
        await ExpectErrorAsync(await MeAsync(client), HttpStatusCode.Unauthorized, "authentication_required");
        await ExpectErrorAsync(await MeAsync(client, "invalid-token"), HttpStatusCode.Unauthorized, "authentication_required");

        app.Clock.Advance(TimeSpan.FromMinutes(10));
        await ExpectErrorAsync(await MeAsync(client, session.AccessToken), HttpStatusCode.Unauthorized, "authentication_required");
    }

    [Fact]
    public async Task FiveFailedPasswordsLockTheAccountWithoutRevealingItsExistence()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        await ReadDataAsync(await RegisterAsync(client, "employee"), HttpStatusCode.Created);

        await ExpectErrorAsync(await LoginAsync(client, "unknown"),
            HttpStatusCode.Unauthorized, "invalid_credentials");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await ExpectErrorAsync(await LoginAsync(client, "employee", "wrong password"),
                HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        await ExpectErrorAsync(await LoginAsync(client, "employee"),
            HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Fact]
    public async Task RefreshRotatesOnceReplaysRevokeTheSessionAndLogoutClearsTheCookie()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        await ReadDataAsync(await RegisterAsync(client, "employee"), HttpStatusCode.Created);

        var session = await ReadSessionAsync(await LoginAsync(client, "employee"));
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var storedHash = await database.Database.SqlQueryRaw<string>("SELECT Hash AS Value FROM RefreshTokens").SingleAsync();
            var token = session.Cookie[(CookieName.Length + 1)..];
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), storedHash);
        }

        var rotated = await ReadSessionAsync(await PostAsync(client, "refresh", cookie: session.Cookie));
        Assert.NotEqual(session.Cookie, rotated.Cookie);
        Assert.Equal(session.UserId, rotated.UserId);
        await ExpectInvalidRefreshAsync(await PostAsync(client, "refresh", cookie: session.Cookie));
        await ExpectInvalidRefreshAsync(await PostAsync(client, "refresh", cookie: rotated.Cookie));

        var secondSession = await ReadSessionAsync(await LoginAsync(client, "employee"));
        var logout = await PostAsync(client, "logout", cookie: secondSession.Cookie);
        AssertCookieCleared(logout);
        Assert.Equal(JsonValueKind.Null, (await ReadDataAsync(logout)).ValueKind);
        await ExpectInvalidRefreshAsync(await PostAsync(client, "refresh", cookie: secondSession.Cookie));
        await ReadDataAsync(await MeAsync(client, secondSession.AccessToken));
        await ReadDataAsync(await PostAsync(client, "logout", cookie: secondSession.Cookie));

        var expiring = await ReadSessionAsync(await LoginAsync(client, "employee"));
        app.Clock.Advance(TimeSpan.FromDays(7));
        await ExpectInvalidRefreshAsync(await PostAsync(client, "refresh", cookie: expiring.Cookie));
    }

    [Fact]
    public async Task ConcurrentUseOfOneRefreshTokenHasOneWinnerThenRevokesItsReplacement()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        await ReadDataAsync(await RegisterAsync(client, "employee"), HttpStatusCode.Created);
        var original = await ReadSessionAsync(await LoginAsync(client, "employee"));

        var responses = await Task.WhenAll(
            Task.Run(() => PostAsync(client, "refresh", cookie: original.Cookie)),
            Task.Run(() => PostAsync(client, "refresh", cookie: original.Cookie)));

        var rotated = await ReadSessionAsync(Assert.Single(responses, reply => reply.StatusCode == HttpStatusCode.OK));
        await ExpectInvalidRefreshAsync(Assert.Single(responses, reply => reply.StatusCode == HttpStatusCode.Unauthorized));
        await ExpectInvalidRefreshAsync(await PostAsync(client, "refresh", cookie: rotated.Cookie));
    }

    [Fact]
    public async Task AuthPostsRequireHttpsAndTrustedRequestsAndApplyPerIpThrottling()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        using var insecureClient = app.CreateAuthClient("http://localhost:5080");
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        Assert.Equal("bearer", document.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("Bearer").GetProperty("scheme").GetString());
        var paths = document.GetProperty("paths");
        var loginHeader = Assert.Single(paths.GetProperty("/api/auth/login").GetProperty("post").GetProperty("parameters").EnumerateArray());
        Assert.Equal(RequestHeader, loginHeader.GetProperty("name").GetString());
        Assert.True(loginHeader.GetProperty("required").GetBoolean());
        Assert.True(Assert.Single(paths.GetProperty("/api/auth/me").GetProperty("get")
            .GetProperty("security").EnumerateArray()).TryGetProperty("Bearer", out _));

        await ExpectErrorAsync(await PostAsync(insecureClient, "logout"), HttpStatusCode.BadRequest, "https_required");
        await ExpectErrorAsync(await PostAsync(client, "logout", includeHeader: false), HttpStatusCode.Forbidden, "forbidden");
        await ExpectErrorAsync(await PostAsync(client, "logout", origin: "https://untrusted.example"),
            HttpStatusCode.Forbidden, "forbidden");
        await ExpectErrorAsync(await PostAsync(client, "logout", origin: "null"), HttpStatusCode.Forbidden, "forbidden");

        var credentialed = await PostAsync(client, "logout", origin: "https://localhost:4200");
        Assert.Equal("https://localhost:4200", Assert.Single(credentialed.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(credentialed.Headers.GetValues("Access-Control-Allow-Credentials")));
        await ReadDataAsync(credentialed);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await ExpectErrorAsync(await RegisterAsync(client, "-bad"), HttpStatusCode.BadRequest, "validation_failed");
        }

        await ExpectErrorAsync(await RegisterAsync(client, "another.user"), HttpStatusCode.TooManyRequests, "too_many_requests");
    }

    [Fact]
    public async Task DevelopmentSeedsAreIdempotentAndProductionAllowsPublicRegistration()
    {
        await using var first = new AuthApi(seedPassword: Password);
        string aliceId;
        using (var client = first.CreateAuthClient())
        {
            aliceId = (await ReadSessionAsync(await LoginAsync(client, "demo.alice"))).UserId;
            await ReadSessionAsync(await LoginAsync(client, "demo.bob"));
        }

        await using var restarted = new AuthApi(seedPassword: "changed seed password", databasePath: first.DatabasePath);
        using (var client = restarted.CreateAuthClient())
        {
            Assert.Equal(aliceId, (await ReadSessionAsync(await LoginAsync(client, "demo.alice"))).UserId);
        }

        await using var production = new AuthApi(environment: Environments.Production, seedPassword: Password);
        using var productionClient = production.CreateAuthClient();
        await production.MigrateAsync();
        await ExpectErrorAsync(await LoginAsync(productionClient, "demo.alice"),
            HttpStatusCode.Unauthorized, "invalid_credentials");
        await ReadDataAsync(await RegisterAsync(productionClient, "public.user"), HttpStatusCode.Created);
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string username, string password = Password) =>
        PostAsync(client, "register", new { username, displayName = "Test Employee", password });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password = Password) =>
        PostAsync(client, "login", new { username, password });

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string endpoint, object? body = null, string? cookie = null,
        string? origin = null, bool includeHeader = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/auth/{endpoint}");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (includeHeader)
        {
            request.Headers.Add(RequestHeader, "1");
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> MeAsync(HttpClient client, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task<Session> ReadSessionAsync(HttpResponseMessage response)
    {
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith($"{CookieName}=", cookie, StringComparison.Ordinal);
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; expires=", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("; domain=", cookie, StringComparison.OrdinalIgnoreCase);

        var data = await ReadDataAsync(response);
        Assert.Equal("Bearer", data.GetProperty("tokenType").GetString());
        Assert.Equal(600, data.GetProperty("expiresIn").GetInt64());
        Assert.False(data.TryGetProperty("refreshToken", out _));
        return new Session(cookie.Split(';', 2)[0], data.GetProperty("accessToken").GetString()!,
            data.GetProperty("user").GetProperty("id").GetString()!);
    }

    private static async Task<JsonElement> ReadDataAsync(
        HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.OK)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, envelope.GetProperty("error").ValueKind);
            return envelope.GetProperty("data");
        }
    }

    private static async Task ExpectErrorAsync(HttpResponseMessage response, HttpStatusCode status, string key)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, envelope.GetProperty("data").ValueKind);
            var error = envelope.GetProperty("error");
            Assert.Equal(key, error.GetProperty("messageKey").GetString());
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("messageEn").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("messageAr").GetString()));
        }
    }

    private static async Task ExpectInvalidRefreshAsync(HttpResponseMessage response)
    {
        AssertCookieCleared(response);
        await ExpectErrorAsync(response, HttpStatusCode.Unauthorized, "authentication_required");
    }

    private static void AssertCookieCleared(HttpResponseMessage response) =>
        Assert.StartsWith($"{CookieName}=;", Assert.Single(response.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);

    private sealed record Session(string Cookie, string AccessToken, string UserId);

    private sealed class AuthApi(
        string environment = "Development", string? seedPassword = null, string? databasePath = null)
        : WebApplicationFactory<AuthController>
    {
        public string DatabasePath { get; } = databasePath ?? Path.Combine(Path.GetTempPath(), $"digitalhub-auth-{Guid.NewGuid():N}.db");
        public TestClock Clock { get; } = new();

        public HttpClient CreateAuthClient(string origin = "https://localhost:7080") => CreateClient(new()
        {
            BaseAddress = new Uri(origin),
            HandleCookies = false,
            AllowAutoRedirect = false
        });

        public async Task MigrateAsync()
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(values => values.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [HostDefaults.EnvironmentKey] = environment,
                ["ConnectionStrings:AppDb"] = $"Data Source={DatabasePath};Pooling=False;Default Timeout=5",
                ["Auth:SeedUsers:AlicePassword"] = seedPassword,
                ["Auth:SeedUsers:BobPassword"] = seedPassword
            }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            if (databasePath is null)
            {
                File.Delete(DatabasePath);
                File.Delete($"{DatabasePath}-shm");
                File.Delete($"{DatabasePath}-wal");
            }
        }
    }

    private sealed class TestClock : TimeProvider
    {
        private long offset;

        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddTicks(Interlocked.Read(ref offset));

        public void Advance(TimeSpan duration) => Interlocked.Add(ref offset, duration.Ticks);
    }
}
