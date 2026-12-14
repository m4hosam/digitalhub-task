using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApi.Controllers.Authentication;
using Xunit;

namespace WebApi.Tests;

public sealed class AuthenticationTests
{
    private const string Password = " a long test passphrase ";
    private const string CookieName = "__Host-DigitalHub-Session";
    private const string CsrfCookieName = "__Host-DigitalHub-Csrf";
    private const string RequestHeader = "X-XSRF-TOKEN";

    [Fact]
    public async Task RegistrationAndLoginUseTheSameIdAndEnforceSessionExpiry()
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
        Assert.Equal(profileId, (await ReadDataAsync(await MeAsync(client, session.Cookie))).GetProperty("id").GetString());
        await ExpectErrorAsync(await MeAsync(client), HttpStatusCode.Unauthorized, "authentication_required");
        await ExpectErrorAsync(await MeAsync(client, $"{CookieName}=invalid"), HttpStatusCode.Unauthorized, "authentication_required");
        using var bearer = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        bearer.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "legacy-token");
        await ExpectErrorAsync(await client.SendAsync(bearer), HttpStatusCode.Unauthorized, "authentication_required");

        app.Clock.Advance(TimeSpan.FromDays(7));
        await ExpectErrorAsync(await MeAsync(client, session.Cookie), HttpStatusCode.Unauthorized, "authentication_required");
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
    public async Task LoginReplacesThePreviousServerSessionAndLogoutRevokesTheCookieImmediately()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        await ReadDataAsync(await RegisterAsync(client, "employee"), HttpStatusCode.Created);

        var csrf = await GetCsrfAsync(client);
        var session = await ReadSessionAsync(await PostAsync(client, "/api/auth/login",
            new { username = "employee", password = Password }, csrf: csrf));
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var storedUserId = await database.Database.SqlQueryRaw<string>("SELECT UserId AS Value FROM LoginSessions").SingleAsync();
            Assert.Equal(session.UserId, storedUserId);
        }

        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: csrf, sessionCookie: session.Cookie),
            HttpStatusCode.Forbidden, "invalid_csrf_token");
        var activeCsrf = await GetCsrfAsync(client, session.Cookie, csrf);
        var replacement = await ReadSessionAsync(await PostAsync(client, "/api/auth/login",
            new { username = "employee", password = Password }, activeCsrf, session.Cookie));
        Assert.NotEqual(session.Cookie, replacement.Cookie);
        Assert.Equal(session.UserId, replacement.UserId);
        await ExpectErrorAsync(await MeAsync(client, session.Cookie), HttpStatusCode.Unauthorized, "authentication_required");
        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: activeCsrf, sessionCookie: replacement.Cookie),
            HttpStatusCode.Forbidden, "invalid_csrf_token");

        var replacementCsrf = await GetCsrfAsync(client, replacement.Cookie, activeCsrf);
        var logout = await PostAsync(client, "/api/auth/logout", csrf: replacementCsrf, sessionCookie: replacement.Cookie);
        Assert.StartsWith($"{CookieName}=;", Assert.Single(logout.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, (await ReadDataAsync(logout)).ValueKind);
        await ExpectErrorAsync(await MeAsync(client, replacement.Cookie), HttpStatusCode.Unauthorized, "authentication_required");
        await ReadDataAsync(await PostAsync(client, "/api/auth/logout", csrf: await GetCsrfAsync(client)));
    }

    [Fact]
    public async Task CsrfProtectionAlsoAppliesToAuthenticatedWritesOutsideTheAuthController()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        await ReadDataAsync(await RegisterAsync(client, "employee"), HttpStatusCode.Created);
        var session = await ReadSessionAsync(await LoginAsync(client, "employee"));
        var csrf = await GetCsrfAsync(client, session.Cookie);
        var otherSession = await ReadSessionAsync(await LoginAsync(client, "employee"));
        using var anonymous = await PostAsync(client, "/api/session-test");
        using var missingCsrf = await PostAsync(client, "/api/session-test", sessionCookie: session.Cookie);
        using var mismatchedCsrf = await PostAsync(client, "/api/session-test", csrf: csrf, sessionCookie: otherSession.Cookie);
        using var success = await PostAsync(client, "/api/session-test", csrf: csrf, sessionCookie: session.Cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, mismatchedCsrf.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
    }

    [Fact]
    public async Task AuthPostsRequireHttpsAndTrustedRequestsAndApplyPerIpThrottling()
    {
        await using var app = new AuthApi();
        using var client = app.CreateAuthClient();
        using var insecureClient = app.CreateAuthClient("http://localhost:5080");
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        Assert.Equal(CookieName, document.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("SessionCookie").GetProperty("name").GetString());
        var paths = document.GetProperty("paths");
        var loginHeader = Assert.Single(paths.GetProperty("/api/auth/login").GetProperty("post").GetProperty("parameters").EnumerateArray());
        Assert.Equal(RequestHeader, loginHeader.GetProperty("name").GetString());
        Assert.True(loginHeader.GetProperty("required").GetBoolean());
        Assert.True(Assert.Single(paths.GetProperty("/api/auth/me").GetProperty("get")
            .GetProperty("security").EnumerateArray()).TryGetProperty("SessionCookie", out _));
        Assert.False(paths.TryGetProperty("/api/auth/refresh", out _));

        var csrf = await GetCsrfAsync(client);
        await ExpectErrorAsync(await PostAsync(insecureClient, "/api/auth/logout"), HttpStatusCode.BadRequest, "https_required");
        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: csrf, includeHeader: false),
            HttpStatusCode.Forbidden, "invalid_csrf_token");
        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: csrf with { Token = "invalid" }),
            HttpStatusCode.Forbidden, "invalid_csrf_token");
        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: csrf, origin: "https://untrusted.example"),
            HttpStatusCode.Forbidden, "forbidden");
        await ExpectErrorAsync(await PostAsync(client, "/api/auth/logout", csrf: csrf, origin: "null"),
            HttpStatusCode.Forbidden, "forbidden");

        var credentialed = await PostAsync(client, "/api/auth/logout", csrf: csrf, origin: "https://localhost:4200");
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

    [Fact]
    public async Task UpgradingTheDatabasePreservesUserIdsAndPasswords()
    {
        await using var app = new AuthApi(environment: Environments.Production);
        using var client = app.CreateAuthClient();
        await app.MigrateAsync("20261214215513_AddAuthentication");
        var profile = await ReadDataAsync(await RegisterAsync(client, "existing.user"), HttpStatusCode.Created);

        await app.MigrateAsync();
        var session = await ReadSessionAsync(await LoginAsync(client, "existing.user"));
        Assert.Equal(profile.GetProperty("id").GetString(), session.UserId);
        await ReadDataAsync(await MeAsync(client, session.Cookie));
    }

    private static async Task<HttpResponseMessage> RegisterAsync(HttpClient client, string username, string password = Password) =>
        await PostAsync(client, "/api/auth/register", new { username, displayName = "Test Employee", password },
            csrf: await GetCsrfAsync(client));

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password = Password) =>
        await PostAsync(client, "/api/auth/login", new { username, password }, csrf: await GetCsrfAsync(client));

    private static async Task<CsrfCredentials> GetCsrfAsync(
        HttpClient client, string? sessionCookie = null, CsrfCredentials? previous = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/csrf");
        AddCookies(request, sessionCookie, previous?.Cookie);
        var response = await client.SendAsync(request);
        var cookie = response.Headers.Contains("Set-Cookie")
            ? ReadSecureCookie(response, CsrfCookieName)
            : Assert.IsType<string>(previous?.Cookie);
        var data = await ReadDataAsync(response);
        return new CsrfCredentials(cookie, data.GetProperty("csrfToken").GetString()!);
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string path, object? body = null, CsrfCredentials? csrf = null, string? sessionCookie = null,
        string? origin = null, bool includeHeader = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (csrf is not null && includeHeader)
        {
            request.Headers.Add(RequestHeader, csrf.Token);
        }

        AddCookies(request, sessionCookie, csrf?.Cookie);

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> MeAsync(HttpClient client, string? cookie = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        AddCookies(request, cookie);
        return await client.SendAsync(request);
    }

    private static void AddCookies(HttpRequestMessage request, params string?[] cookies)
    {
        var header = string.Join("; ", cookies.OfType<string>());
        if (header.Length != 0)
        {
            request.Headers.Add("Cookie", header);
        }
    }

    private static async Task<Session> ReadSessionAsync(HttpResponseMessage response)
    {
        var cookie = ReadSecureCookie(response, CookieName);
        var data = await ReadDataAsync(response);
        Assert.Equal(new[] { "displayName", "id", "username" }, data.EnumerateObject().Select(property => property.Name).Order());
        return new Session(cookie, data.GetProperty("id").GetString()!);
    }

    private static string ReadSecureCookie(HttpResponseMessage response, string name)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith($"{name}=", cookie, StringComparison.Ordinal);
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("; domain=", cookie, StringComparison.OrdinalIgnoreCase);
        return cookie.Split(';', 2)[0];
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

    private sealed record Session(string Cookie, string UserId);
    private sealed record CsrfCredentials(string Cookie, string Token);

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

        public async Task MigrateAsync(string? targetMigration = null)
        {
            await using var scope = Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await database.GetService<IMigrator>().MigrateAsync(targetMigration);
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
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                services.AddControllers().AddApplicationPart(typeof(SessionTestController).Assembly);
            });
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

[ApiController]
[Authorize]
[Route("api/session-test")]
public sealed class SessionTestController : ControllerBase
{
    [HttpPost]
    public IActionResult Write() => NoContent();
}
