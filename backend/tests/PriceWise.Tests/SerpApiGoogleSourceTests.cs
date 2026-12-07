using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using PriceWise.Application.Abstractions;
using PriceWise.Infrastructure.Live;

namespace PriceWise.Tests;

public class SerpApiGoogleSourceTests
{
    // Shaped like a real SerpApi "google" response for "realme Buds T200x".
    private const string WebResponse = """
        {
          "organic_results": [
            { "title": "Buy realme Buds T200x with 25dB ANC,12.4mm Dynamic ...", "source": "Flipkart",
              "link": "https://www.flipkart.com/realme-buds-t200x/p/1", "thumbnail": "https://img/f.png",
              "rich_snippet": { "top": { "detected_extensions": { "rating": 4.3, "reviews": 141407, "price": 1598.0, "currency": "₹" },
                                         "extensions": ["4.3(1,41,407)", "₹1,598.00", "In stock", "Free delivery"] } } },
            { "title": "realme Buds T200x True Wireless Earbuds with 12.4mm ...", "source": "Amazon.in",
              "link": "https://www.amazon.in/dp/B0FBR6HGXM",
              "rich_snippet": { "top": { "detected_extensions": { "rating": 4.1, "reviews": 35971 } } } },
            { "title": "realme Buds T200x True Wireless Earbuds with 12.4mm ...", "source": "Vijay Sales",
              "link": "https://www.vijaysales.com/p/1",
              "rich_snippet": { "top": { "detected_extensions": { "rating": 4.8, "reviews": 785, "price": 1899.0 },
                                         "extensions": ["₹1,899.00", "Out of stock"] } } },
            { "title": "realme Buds T200x with ANC & App Support Heavy Testing", "source": "YouTube · Mr LazyTech",
              "link": "https://www.youtube.com/watch?v=x" },
            { "title": "realme Buds T200x Price History & Price Drop Alerts", "source": "Pricehistoryapp",
              "link": "https://pricehistoryapp.com/product/realme-buds-t200x",
              "rich_snippet": { "top": { "detected_extensions": { "rating": 4.0, "reviews": 29, "price": 1499.0 } } } }
          ]
        }
        """;

    private const string ShoppingResponse = """
        {
          "shopping_results": [
            { "title": "Apple iPhone 15 (128 GB) - Black", "source": "Amazon.in", "extracted_price": 65999,
              "extracted_old_price": 79900, "link": "https://www.amazon.in/dp/x", "thumbnail": "https://img/1.jpg",
              "rating": 4.6, "reviews": 48213, "delivery": "Free delivery" },
            { "title": "APPLE iPhone 15 (Black, 128 GB)", "source": "Flipkart - Retailnet", "extracted_price": 64999,
              "product_link": "https://www.google.com/shopping/product/1" },
            { "title": "No price listing", "source": "Somewhere" },
            { "title": "Odd old price", "source": "", "extracted_price": 500, "extracted_old_price": 400 }
          ]
        }
        """;

    private const string EmptyWeb = """{ "organic_results": [] }""";

    [Fact]
    public async Task Web_results_with_a_price_become_offers_with_direct_store_links()
    {
        var (source, handler) = Create(new() { ["google"] = (HttpStatusCode.OK, WebResponse) });

        var offers = await source.SearchAsync("realme buds t200x", CancellationToken.None);

        // Amazon shows no price, YouTube is a video and Pricehistoryapp is a price tracker, so all three are skipped.
        Assert.Equal(["Flipkart", "Vijay Sales"], offers.Select(o => o.Store));
        var flipkart = offers[0];
        Assert.Equal("realme Buds T200x with 25dB ANC,12.4mm Dynamic", flipkart.Title);
        Assert.Equal(1598, flipkart.Price);
        Assert.Equal("https://www.flipkart.com/realme-buds-t200x/p/1", flipkart.Url);
        Assert.Equal(4.3, flipkart.Rating);
        Assert.Equal(141407, flipkart.ReviewCount);
        Assert.Equal("Free delivery", flipkart.Delivery);
        Assert.True(flipkart.InStock);
        Assert.False(offers[1].InStock);

        Assert.Equal(["google"], handler.Engines); // no backup search needed
    }

    [Fact]
    public async Task Shopping_is_the_backup_when_the_web_has_no_priced_listing()
    {
        var (source, handler) = Create(new()
        {
            ["google"] = (HttpStatusCode.OK, EmptyWeb),
            ["google_shopping"] = (HttpStatusCode.OK, ShoppingResponse),
        });

        var offers = await source.SearchAsync("iphone 15", CancellationToken.None);

        Assert.Equal(["google", "google_shopping"], handler.Engines);
        Assert.Equal(3, offers.Count); // the listing without a price is skipped
        var amazon = offers[0];
        Assert.Equal("Amazon", amazon.Store);
        Assert.Equal(65999, amazon.Price);
        Assert.Equal(79900, amazon.Mrp);
        Assert.Equal("https://img/1.jpg", amazon.ImageUrl);
        Assert.Equal("Flipkart", offers[1].Store);
        Assert.Equal("https://www.google.com/shopping/product/1", offers[1].Url);
        Assert.Null(offers[2].Mrp); // an "old price" below the price is not a real MRP

        var uri = handler.LastRequest!.RequestUri!.AbsoluteUri;
        Assert.Contains("q=iphone%2015", uri);
        Assert.Contains("gl=in", uri);
    }

    [Fact]
    public async Task The_backup_is_skipped_when_the_daily_limit_has_no_room()
    {
        var (source, handler) = Create(new() { ["google"] = (HttpStatusCode.OK, EmptyWeb) }, dailyLimit: 1);

        Assert.Empty(await source.SearchAsync("iphone 15", CancellationToken.None));
        Assert.Equal(["google"], handler.Engines);
    }

    [Fact]
    public async Task Stops_calling_the_api_after_the_daily_limit()
    {
        var (source, handler) = Create(new() { ["google"] = (HttpStatusCode.OK, WebResponse) }, dailyLimit: 1);

        await source.SearchAsync("realme buds t200x", CancellationToken.None);
        var error = await Assert.ThrowsAsync<PriceSourceUnavailableException>(
            () => source.SearchAsync("galaxy", CancellationToken.None));

        Assert.Equal("Daily limit reached", error.Message);
        Assert.Single(handler.Engines);
    }

    [Fact]
    public async Task Failed_calls_do_not_use_up_the_daily_limit()
    {
        var (source, _) = Create(new() { ["google"] = (HttpStatusCode.Unauthorized, """{ "error": "Invalid API key." }""") }, dailyLimit: 1);

        var error = await Assert.ThrowsAsync<PriceSourceUnavailableException>(
            () => source.SearchAsync("iphone", CancellationToken.None));
        Assert.Equal("API key rejected", error.Message);

        // The refund means the next call still reaches the API (and fails the same way, not with "Daily limit").
        error = await Assert.ThrowsAsync<PriceSourceUnavailableException>(
            () => source.SearchAsync("iphone", CancellationToken.None));
        Assert.Equal("API key rejected", error.Message);
    }

    [Fact]
    public async Task No_results_from_google_is_an_empty_search_not_a_failure()
    {
        const string none = """{ "error": "Google hasn't returned any results for this query." }""";
        var (source, _) = Create(new() { ["google"] = (HttpStatusCode.OK, none), ["google_shopping"] = (HttpStatusCode.OK, none) });

        Assert.Empty(await source.SearchAsync("zzzz qqqq", CancellationToken.None));
    }

    [Theory]
    [InlineData("Amazon.in", "Amazon")]
    [InlineData("amazon.in", "Amazon")]
    [InlineData("Flipkart - Retailnet", "Flipkart")]
    [InlineData("Samsung.com", "Samsung")]
    [InlineData("desertcart.com.sa", "Desertcart")]
    [InlineData("Shopsy By Flipkart", "Shopsy By Flipkart")]
    [InlineData("", "Other store")]
    [InlineData(null, "Other store")]
    public void Store_names_are_shown_as_shoppers_know_them(string? source, string expected) =>
        Assert.Equal(expected, SerpApiGoogleSource.NormalizeStore(source));

    [Theory]
    [InlineData("https://pricehistoryapp.com/product/x", "Pricehistoryapp", true)]
    [InlineData("https://www.smartprix.com/mobiles/x", "Smartprix", true)]
    [InlineData("https://m.91mobiles.com/x", null, true)] // subdomain of a tracker
    [InlineData(null, "MySmartPrice", true)] // Google Shopping may give only the name
    [InlineData(null, "Price History App", true)]
    [InlineData("https://www.flipkart.com/p/1", "Flipkart", false)]
    [InlineData("https://www.amazon.in/dp/1", "Amazon.in", false)]
    [InlineData("https://notsmartprix.com/x", "Some Store", false)] // only the exact site or its subdomains
    [InlineData(null, null, false)]
    public void Price_trackers_and_comparison_sites_are_not_stores(string? link, string? source, bool expected) =>
        Assert.Equal(expected, SerpApiGoogleSource.IsNotAStore(link, source));

    [Fact]
    public async Task Shopping_results_from_comparison_sites_are_skipped()
    {
        const string response = """
            { "shopping_results": [
                { "title": "Apple iPhone 15 (128 GB)", "source": "Smartprix", "extracted_price": 52999 },
                { "title": "Apple iPhone 15 (128 GB)", "source": "Croma", "extracted_price": 64990 } ] }
            """;
        var (source, _) = Create(new() { ["google"] = (HttpStatusCode.OK, EmptyWeb), ["google_shopping"] = (HttpStatusCode.OK, response) });

        var offers = await source.SearchAsync("iphone 15", CancellationToken.None);

        Assert.Equal(["Croma"], offers.Select(o => o.Store));
    }

    [Theory]
    [InlineData("Buy realme Buds T200x with 25dB ANC,12.4mm Dynamic ...", "realme Buds T200x with 25dB ANC,12.4mm Dynamic")]
    [InlineData("Sony WH-1000XM5 Headphones…", "Sony WH-1000XM5 Headphones")]
    [InlineData("OnePlus Nord 6", "OnePlus Nord 6")]
    [InlineData("Apple iPhone 15 128 GB Green Online at Best Price ...", "Apple iPhone 15 128 GB Green")]
    public void Search_result_titles_are_tidied(string title, string expected) =>
        Assert.Equal(expected, SerpApiGoogleSource.CleanTitle(title));

    [Fact]
    public async Task Duplicate_listings_are_merged()
    {
        const string body = """
            { "shopping_results": [
              { "title": "OnePlus Nord 6", "source": "Amazon.in", "extracted_price": 48999 },
              { "title": "OnePlus Nord 6", "source": "amazon.in", "extracted_price": 48999 },
              { "title": "OnePlus Nord 6", "source": "Amazon.in", "extracted_price": 47999 }
            ] }
            """;
        var (source, _) = Create(new() { ["google"] = (HttpStatusCode.OK, EmptyWeb), ["google_shopping"] = (HttpStatusCode.OK, body) });

        var offers = await source.SearchAsync("oneplus nord 6", CancellationToken.None);

        Assert.Equal([48999m, 47999m], offers.Select(o => o.Price));
    }

    [Fact]
    public void Daily_quota_resets_the_next_day()
    {
        var time = new ManualTime { Now = new DateTimeOffset(2026, 12, 5, 23, 0, 0, TimeSpan.Zero) };
        var quota = new DailyQuota(time, limit: 1);

        Assert.True(quota.TryConsume());
        Assert.False(quota.TryConsume());
        Assert.False(quota.HasRemaining);

        time.Now = time.Now.AddHours(2);
        Assert.True(quota.HasRemaining);
        Assert.True(quota.TryConsume());
    }

    private static (SerpApiGoogleSource Source, StubHandler Handler) Create(
        Dictionary<string, (HttpStatusCode Status, string Body)> responses, int dailyLimit = 10)
    {
        var handler = new StubHandler(responses);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://serpapi.test/") };
        var options = Options.Create(new SerpApiOptions { ApiKey = "test-key", DailyLimit = dailyLimit });
        return (new SerpApiGoogleSource(http, options, new DailyQuota(TimeProvider.System, dailyLimit)), handler);
    }

    /// <summary>Answers each SerpApi engine ("google", "google_shopping") with a canned response.</summary>
    private sealed class StubHandler(Dictionary<string, (HttpStatusCode Status, string Body)> responses) : HttpMessageHandler
    {
        public List<string> Engines { get; } = [];

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastRequest = request;
            var engine = request.RequestUri!.Query.TrimStart('?').Split('&')
                .Select(p => p.Split('=', 2))
                .First(p => p[0] == "engine")[1];
            Engines.Add(engine);

            var (status, body) = responses[engine];
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
