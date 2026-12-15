using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApi.Controllers.Authentication;

namespace WebApi.Tests;

internal sealed class AuthApi(
    string environment = "Development", string? seedPassword = null, string? databasePath = null,
    DateTimeOffset? fixedUtcNow = null, bool migrateOnStartup = false) : WebApplicationFactory<AuthController>
{
    public string DatabasePath { get; } = databasePath ?? Path.Combine(Path.GetTempPath(), $"digitalhub-api-{Guid.NewGuid():N}.db");
    public TestClock Clock { get; } = new(fixedUtcNow);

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
        var settings = new Dictionary<string, string?>
        {
            [HostDefaults.EnvironmentKey] = environment,
            ["ConnectionStrings:AppDb"] = $"Data Source={DatabasePath};Pooling=False;Default Timeout=5",
            ["Database:MigrateOnStartup"] = migrateOnStartup.ToString()
        };
        if (seedPassword is not null)
        {
            settings["Auth:SeedUsers:AlicePassword"] = seedPassword;
            settings["Auth:SeedUsers:BobPassword"] = seedPassword;
        }
        builder.ConfigureHostConfiguration(values => values.AddInMemoryCollection(settings));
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

internal sealed class TestClock(DateTimeOffset? fixedUtcNow) : TimeProvider
{
    private long offset;

    public override DateTimeOffset GetUtcNow() =>
        (fixedUtcNow ?? DateTimeOffset.UtcNow).AddTicks(Interlocked.Read(ref offset));

    public void Advance(TimeSpan duration) => Interlocked.Add(ref offset, duration.Ticks);
}
