using PriceWise.Application.Abstractions;
using PriceWise.Application.Matching;
using PriceWise.Domain;

namespace PriceWise.Infrastructure.Mock;

/// <summary>
/// Pretends to be an online store. Results are deterministic (same query, same prices) so demos and tests are
/// repeatable. Replace or supplement with a real adapter (e.g. a shopping-search API) behind <see cref="IPriceSource"/>.
/// </summary>
public sealed class MockStoreSource(MockStoreProfile profile) : IPriceSource
{
    public string StoreName => profile.Name;

    public bool IsDemo => true;

    public async Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct)
    {
        await Task.Delay(profile.LatencyMs, ct);

        var queryTokens = TitleNormalizer.Tokenize(query);
        if (queryTokens.Count == 0)
        {
            return [];
        }

        return MockCatalog.Items
            .Where(item => Matches(item, queryTokens))
            .Select(item => (Item: item, Hash: StableHash($"{profile.Name}|{item.Brand}|{item.Name}|{item.Variant}")))
            .Where(x => x.Hash % 10 != 0) // roughly 1 in 10 products isn't listed at this store
            .Select(x => ToOffer(x.Item, x.Hash, query))
            .ToList();
    }

    private static bool Matches(CatalogItem item, IReadOnlyList<string> queryTokens)
    {
        var itemTokens = TitleNormalizer.Tokenize(
            $"{item.Brand} {item.Name} {item.Variant} {item.Color} {item.Kind} {item.Category}");
        return queryTokens.All(q => itemTokens.Any(t => t.StartsWith(q, StringComparison.Ordinal)));
    }

    private Offer ToOffer(CatalogItem item, uint hash, string query)
    {
        var spread = profile.MaxPriceFactor - profile.MinPriceFactor;
        var factor = 1 + profile.MinPriceFactor + spread * (hash % 1000) / 1000m;
        // Round to a "retail looking" price such as 68,499.
        var price = Math.Max(Math.Round(item.BasePrice * factor / 100) * 100 - 1, 99);

        return new Offer
        {
            Store = profile.Name,
            Title = profile.FormatTitle(item),
            Brand = item.Brand,
            Category = item.Category,
            Price = price,
            Mrp = item.Mrp,
            Url = string.Format(profile.SearchUrl, Uri.EscapeDataString(query)),
            Rating = Math.Round(Math.Clamp(item.Rating + ((int)(hash % 5) - 2) / 10.0, 1, 5), 1),
            ReviewCount = (int)(item.ReviewCount * (0.5 + hash % 100 / 100.0)),
            InStock = hash % 10 != 1,
            Delivery = profile.Delivery,
        };
    }

    // string.GetHashCode is randomized per process, so use FNV-1a for repeatable results.
    private static uint StableHash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash = (hash ^ c) * 16777619u;
        }

        return hash;
    }
}
