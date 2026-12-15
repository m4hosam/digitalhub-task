using Core.Repositories;
using Infrastructure.Persistence.Data;
using Infrastructure.Repository;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(sqlite.ConnectionString));
        services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
        services.AddScoped<IBookingRepository, BookingRepository>();
        return services;
    }
}
