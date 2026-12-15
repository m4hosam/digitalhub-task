using Microsoft.Extensions.DependencyInjection;
using Services.Bookings;

namespace Services.DependencyInjection;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<BookingService>();
        return services;
    }
}
