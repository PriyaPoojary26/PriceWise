using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using PriceWise.Application.Abstractions;
using PriceWise.Domain;

namespace PriceWise.Infrastructure.Persistence;

/// <summary>
/// Stores matched products in MongoDB. A document store suits this data: every store returns
/// slightly different fields, and a product with its offers is naturally one document.
/// </summary>
public sealed class MongoProductRepository : IProductRepository
{
    private readonly IMongoCollection<Product> _products;

    static MongoProductRepository()
    {
        // Store money as Decimal128 rather than the driver's default string representation.
        BsonSerializer.TryRegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
    }

    public MongoProductRepository(IMongoClient client, string databaseName)
    {
        _products = client.GetDatabase(databaseName).GetCollection<Product>("products");
    }

    public async Task SaveAsync(IReadOnlyCollection<Product> products, CancellationToken ct)
    {
        if (products.Count == 0)
        {
            return;
        }

        var upserts = products.Select(p =>
            new ReplaceOneModel<Product>(Builders<Product>.Filter.Eq(x => x.Id, p.Id), p) { IsUpsert = true });
        await _products.BulkWriteAsync(upserts, new BulkWriteOptions { IsOrdered = false }, ct);
    }

    public async Task<Product?> GetByIdAsync(string id, CancellationToken ct) =>
        await _products.Find(p => p.Id == id).FirstOrDefaultAsync(ct);
}
