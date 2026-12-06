using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using PriceWise.Application.Abstractions;
using PriceWise.Infrastructure.Live;
using PriceWise.Infrastructure.Mock;
using PriceWise.Infrastructure.Persistence;

namespace PriceWise.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        // Demo stores are always registered: they are the fallback when live data is unavailable.
        foreach (var profile in MockStoreProfile.All)
        {
            services.AddSingleton<IPriceSource>(new MockStoreSource(profile));
        }

        AddLiveSources(services, configuration);

        // In-memory for now; swap for Redis (e.g. Upstash free tier) when running more than one instance.
        services.AddDistributedMemoryCache();

        var mongoConnection = configuration.GetConnectionString("Mongo");
        if (string.IsNullOrWhiteSpace(mongoConnection))
        {
            services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        }
        else
        {
            var databaseName = configuration["Mongo:Database"] ?? "pricewise";
            services.AddSingleton<IMongoClient>(new MongoClient(mongoConnection));
            services.AddSingleton<IProductRepository>(sp =>
                new MongoProductRepository(sp.GetRequiredService<IMongoClient>(), databaseName));
        }

        return services;
    }

    private static void AddLiveSources(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("SerpApi");
        services.Configure<SerpApiOptions>(section);
        var configured = section.Get<SerpApiOptions>()?.IsConfigured ?? false;
        if (!configured)
        {
            return; // No API key: the app runs on demo data only.
        }

        services.AddSingleton(sp => new DailyQuota(
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<IOptions<SerpApiOptions>>().Value.DailyLimit));

        services.AddHttpClient<SerpApiGoogleSource>(client =>
            {
                client.BaseAddress = new Uri("https://serpapi.com/");
                client.Timeout = TimeSpan.FromSeconds(35); // the source's own 30-second limit applies first
            })
            // Request URLs contain the API key, so HttpClient must not log them.
            .RemoveAllLoggers();

        services.AddTransient<IPriceSource>(sp => sp.GetRequiredService<SerpApiGoogleSource>());
    }
}
