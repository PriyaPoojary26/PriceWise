using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using PriceWise.Application.Abstractions;
using PriceWise.Infrastructure.Mock;
using PriceWise.Infrastructure.Persistence;

namespace PriceWise.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        foreach (var profile in MockStoreProfile.All)
        {
            services.AddSingleton<IPriceSource>(new MockStoreSource(profile));
        }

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
}
