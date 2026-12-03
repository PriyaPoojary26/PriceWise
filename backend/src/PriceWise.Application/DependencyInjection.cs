using Microsoft.Extensions.DependencyInjection;
using PriceWise.Application.Matching;
using PriceWise.Application.Search;

namespace PriceWise.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<ProductMatcher>();
        services.AddScoped<SearchService>();
        return services;
    }
}
