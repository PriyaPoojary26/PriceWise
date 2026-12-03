using PriceWise.Domain;

namespace PriceWise.Application.Abstractions;

public interface IProductRepository
{
    Task SaveAsync(IReadOnlyCollection<Product> products, CancellationToken ct);

    Task<Product?> GetByIdAsync(string id, CancellationToken ct);
}
