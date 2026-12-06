using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PriceWise.Application.Abstractions;
using PriceWise.Application.Matching;
using PriceWise.Application.Search;
using PriceWise.Domain;
using PriceWise.Infrastructure.Mock;
using PriceWise.Infrastructure.Persistence;

namespace PriceWise.Tests;

public class SearchServiceTests
{
    private static readonly IPriceSource[] MockStores = MockStoreProfile.All.Select(p => new MockStoreSource(p)).ToArray();

    [Fact]
    public async Task Search_groups_the_same_product_across_stores()
    {
        var result = await CreateService(MockStores).SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        // 128 GB, 256 GB and 15 Pro are three separate products, each sold by several stores.
        Assert.Equal(3, result.Products.Count);
        Assert.All(result.Products, p => Assert.True(p.Offers.Count > 1));
        Assert.All(result.Sources, s => Assert.True(s.Succeeded));
    }

    [Fact]
    public async Task A_failing_store_does_not_break_the_search()
    {
        var service = CreateService([.. MockStores, new FailingSource()]);

        var result = await service.SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        Assert.NotEmpty(result.Products);
        var failed = Assert.Single(result.Sources, s => !s.Succeeded);
        Assert.Equal("Broken Store", failed.Store);
    }

    [Fact]
    public async Task Repeated_search_is_served_from_cache()
    {
        var service = CreateService(MockStores);

        var first = await service.SearchAsync("galaxy", SortOption.Relevance, CancellationToken.None);
        var second = await service.SearchAsync("  Galaxy ", SortOption.Relevance, CancellationToken.None);

        Assert.False(first.FromCache);
        Assert.True(second.FromCache);
        Assert.Equal(first.Products.Count, second.Products.Count);
    }

    [Fact]
    public async Task Price_sort_puts_the_cheapest_product_first()
    {
        var result = await CreateService(MockStores).SearchAsync("apple", SortOption.PriceLowToHigh, CancellationToken.None);

        var prices = result.Products.Select(p => p.LowestPrice!.Value).ToList();
        Assert.Equal(prices.Order(), prices);
    }

    [Fact]
    public async Task Searched_products_can_be_fetched_by_id()
    {
        var service = CreateService(MockStores);
        var result = await service.SearchAsync("sony", SortOption.Relevance, CancellationToken.None);

        var product = await service.GetProductAsync(result.Products[0].Id, CancellationToken.None);

        Assert.NotNull(product);
        Assert.Equal(result.Products[0].Offers.Count, product.Offers.Count);
    }

    [Fact]
    public async Task Demo_stores_alone_give_a_demo_result()
    {
        var result = await CreateService(MockStores).SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        Assert.True(result.IsDemo);
    }

    [Fact]
    public async Task Live_results_are_used_instead_of_demo_data()
    {
        var live = new LiveSource([new Offer { Store = "Amazon.in", Title = "Apple iPhone 15 128 GB", Price = 65999, Url = "https://x" }]);

        var result = await CreateService([.. MockStores, live]).SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        Assert.False(result.IsDemo);
        var product = Assert.Single(result.Products);
        Assert.Equal("Amazon.in", Assert.Single(product.Offers).Store);
        Assert.Equal("Live Shop", Assert.Single(result.Sources).Store);
    }

    [Fact]
    public async Task Demo_data_is_the_fallback_when_live_sources_fail()
    {
        var result = await CreateService([.. MockStores, new FailingSource("Daily limit reached")])
            .SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        Assert.True(result.IsDemo);
        Assert.NotEmpty(result.Products);
        var failed = Assert.Single(result.Sources, s => !s.Succeeded);
        Assert.Equal("Daily limit reached", failed.Error);
    }

    [Fact]
    public async Task A_live_search_with_no_matches_does_not_fall_back_to_demo_data()
    {
        var result = await CreateService([.. MockStores, new LiveSource([])])
            .SearchAsync("iphone 15", SortOption.Relevance, CancellationToken.None);

        Assert.False(result.IsDemo);
        Assert.Empty(result.Products);
    }

    [Fact]
    public void Store_names_show_live_sources_when_configured()
    {
        Assert.Equal(["Live Shop"], CreateService([.. MockStores, new LiveSource([])]).StoreNames);
        Assert.Equal(4, CreateService(MockStores).StoreNames.Count());
    }

    private static SearchService CreateService(IEnumerable<IPriceSource> sources) => new(
        sources,
        new ProductMatcher(),
        new InMemoryProductRepository(),
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
        Options.Create(new SearchOptions()),
        NullLogger<SearchService>.Instance);

    private sealed class FailingSource(string? reason = null) : IPriceSource
    {
        public string StoreName => "Broken Store";

        public Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct) =>
            reason is null
                ? throw new HttpRequestException("Store is down")
                : throw new PriceSourceUnavailableException(reason);
    }

    private sealed class LiveSource(IReadOnlyList<Offer> offers) : IPriceSource
    {
        public string StoreName => "Live Shop";

        public Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct) => Task.FromResult(offers);
    }
}
