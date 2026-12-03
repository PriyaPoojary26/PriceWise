using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using PriceWise.Application.Abstractions;
using PriceWise.Application.Matching;
using PriceWise.Domain;

namespace PriceWise.Application.Search;

public sealed class SearchService(
    IEnumerable<IPriceSource> sources,
    ProductMatcher matcher,
    IProductRepository repository,
    IDistributedCache cache,
    ILogger<SearchService> logger)
{
    // A slow store must not hold up the whole search.
    public static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(8);

    // Prices don't change by the minute, and caching keeps us inside free API quotas.
    private static readonly DistributedCacheEntryOptions CacheOptions =
        new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1) };

    public async Task<SearchResult> SearchAsync(string query, SortOption sort, CancellationToken ct)
    {
        var cacheKey = "search:v1:" + string.Join(' ', TitleNormalizer.Tokenize(query));

        var result = await GetCachedAsync(cacheKey, ct);
        if (result is null)
        {
            var outcomes = await Task.WhenAll(sources.Select(s => QuerySourceAsync(s, query, ct)));
            var products = matcher.Group(outcomes.SelectMany(o => o.Offers));

            await repository.SaveAsync(products, ct);

            result = new SearchResult
            {
                Query = query,
                Products = products,
                Sources = outcomes.Select(o => o.Status).ToList(),
                FetchedAt = DateTimeOffset.UtcNow,
            };

            // Don't cache a total failure; the next request should try the stores again.
            if (result.Sources.Any(s => s.Succeeded))
            {
                await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(result), CacheOptions, ct);
            }
        }

        return result with { Products = Sort(result.Products, sort) };
    }

    public Task<Product?> GetProductAsync(string id, CancellationToken ct) => repository.GetByIdAsync(id, ct);

    private async Task<SearchResult?> GetCachedAsync(string key, CancellationToken ct)
    {
        var json = await cache.GetStringAsync(key, ct);
        return json is null ? null : JsonSerializer.Deserialize<SearchResult>(json)! with { FromCache = true };
    }

    private async Task<(IReadOnlyList<Offer> Offers, SourceStatus Status)> QuerySourceAsync(
        IPriceSource source, string query, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(SourceTimeout);

        try
        {
            var offers = await source.SearchAsync(query, timeout.Token);
            return (offers, new SourceStatus(source.StoreName, true, offers.Count, stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Price source {Store} failed for query {Query}", source.StoreName, query);
            var error = ex is OperationCanceledException ? "Timed out" : "Unavailable";
            return ([], new SourceStatus(source.StoreName, false, 0, stopwatch.ElapsedMilliseconds, error));
        }
    }

    private static IReadOnlyList<Product> Sort(IReadOnlyList<Product> products, SortOption sort) => sort switch
    {
        SortOption.PriceLowToHigh => products.OrderBy(p => p.LowestPrice).ToList(),
        SortOption.PriceHighToLow => products.OrderByDescending(p => p.LowestPrice).ToList(),
        SortOption.Rating => products.OrderByDescending(p => p.AverageRating ?? 0).ToList(),
        // Products sold by more stores are the better comparison, so they come first.
        _ => products.OrderByDescending(p => p.Offers.Count).ThenBy(p => p.LowestPrice).ToList(),
    };
}
