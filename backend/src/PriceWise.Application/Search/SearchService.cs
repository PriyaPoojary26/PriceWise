using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PriceWise.Application.Abstractions;
using PriceWise.Application.Matching;
using PriceWise.Domain;

namespace PriceWise.Application.Search;

public sealed class SearchService(
    IEnumerable<IPriceSource> sources,
    ProductMatcher matcher,
    IProductRepository repository,
    IDistributedCache cache,
    IOptions<SearchOptions> options,
    ILogger<SearchService> logger)
{
    private readonly IReadOnlyList<IPriceSource> liveSources = sources.Where(s => !s.IsDemo).ToList();
    private readonly IReadOnlyList<IPriceSource> demoSources = sources.Where(s => s.IsDemo).ToList();

    public async Task<SearchResult> SearchAsync(string query, SortOption sort, CancellationToken ct)
    {
        var cacheKey = "search:v2:" + string.Join(' ', TitleNormalizer.Tokenize(query));

        var result = await GetCachedAsync(cacheKey, ct);
        if (result is null)
        {
            // Live data first. Demo data only when there is no live source, or every live source failed.
            var outcomes = (await QueryAllAsync(liveSources, query, ct)).ToList();
            var isDemo = !outcomes.Any(o => o.Status.Succeeded);
            if (isDemo)
            {
                outcomes.AddRange(await QueryAllAsync(demoSources, query, ct));
            }

            var products = PriceSanity.RemoveOutliers(matcher.Group(outcomes.SelectMany(o => o.Offers), query));
            await repository.SaveAsync(products, ct);

            result = new SearchResult
            {
                Query = query,
                Products = products,
                Sources = outcomes.Select(o => o.Status).ToList(),
                FetchedAt = DateTimeOffset.UtcNow,
                IsDemo = isDemo,
            };

            // Don't cache a total failure; the next request should try the stores again.
            if (result.Sources.Any(s => s.Succeeded))
            {
                await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(result), CacheOptionsFor(isDemo), ct);
            }
        }

        return result with { Products = Sort(result.Products, sort) };
    }

    public Task<Product?> GetProductAsync(string id, CancellationToken ct) => repository.GetByIdAsync(id, ct);

    /// <summary>The stores users are shown: live ones when configured, otherwise the demo stores.</summary>
    public IEnumerable<string> StoreNames => (liveSources.Count > 0 ? liveSources : demoSources).Select(s => s.StoreName);

    private DistributedCacheEntryOptions CacheOptionsFor(bool isDemo)
    {
        // A demo fallback (live configured but failing) is kept briefly, so live results come back soon.
        var duration = isDemo && liveSources.Count > 0
            ? TimeSpan.FromMinutes(options.Value.FallbackCacheMinutes)
            : TimeSpan.FromHours(options.Value.CacheHours);
        return new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = duration };
    }

    private async Task<SearchResult?> GetCachedAsync(string key, CancellationToken ct)
    {
        var json = await cache.GetStringAsync(key, ct);
        return json is null ? null : JsonSerializer.Deserialize<SearchResult>(json)! with { FromCache = true };
    }

    private async Task<IReadOnlyList<(IReadOnlyList<Offer> Offers, SourceStatus Status)>> QueryAllAsync(
        IReadOnlyList<IPriceSource> group, string query, CancellationToken ct) =>
        group.Count == 0 ? [] : await Task.WhenAll(group.Select(s => QuerySourceAsync(s, query, ct)));

    private async Task<(IReadOnlyList<Offer> Offers, SourceStatus Status)> QuerySourceAsync(
        IPriceSource source, string query, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        // A slow source must not hold up the whole search.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(source.Timeout);

        try
        {
            // Shopping APIs also return "related" products, so keep only listings that match the search.
            var offers = RelevanceFilter.Apply(query, await source.SearchAsync(query, timeout.Token));
            return (offers, new SourceStatus(source.StoreName, true, offers.Count, stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Price source {Store} failed for query {Query}", source.StoreName, query);
            var error = ex switch
            {
                PriceSourceUnavailableException => ex.Message,
                OperationCanceledException => "Timed out",
                _ => "Unavailable",
            };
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
