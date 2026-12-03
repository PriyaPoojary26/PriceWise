using System.Collections.Concurrent;
using PriceWise.Application.Abstractions;
using PriceWise.Domain;

namespace PriceWise.Infrastructure.Persistence;

/// <summary>Used when no MongoDB connection string is configured, so the app runs with zero setup.</summary>
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<string, Product> _products = new();

    public Task SaveAsync(IReadOnlyCollection<Product> products, CancellationToken ct)
    {
        foreach (var product in products)
        {
            _products[product.Id] = product;
        }

        return Task.CompletedTask;
    }

    public Task<Product?> GetByIdAsync(string id, CancellationToken ct) =>
        Task.FromResult(_products.GetValueOrDefault(id));
}
