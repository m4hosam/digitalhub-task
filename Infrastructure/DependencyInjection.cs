using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Queries;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, string contentRoot)
    {
        var sqlite = new SqliteConnectionStringBuilder(connectionString);
        sqlite.ForeignKeys ??= true;
        if (sqlite.Mode != SqliteOpenMode.Memory &&
            sqlite.DataSource is not ("" or ":memory:") &&
            !sqlite.DataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            sqlite.DataSource = Path.GetFullPath(sqlite.DataSource, contentRoot);
        }

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(sqlite.ConnectionString));
        services.AddScoped<RoomQueries>();
        return services;
    }
}
