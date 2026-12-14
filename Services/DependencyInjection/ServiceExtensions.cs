using Microsoft.Extensions.DependencyInjection;
using Services.Books;

namespace Services.DependencyInjection;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        return services.AddScoped<IBookService, BookService>();
    }
}
