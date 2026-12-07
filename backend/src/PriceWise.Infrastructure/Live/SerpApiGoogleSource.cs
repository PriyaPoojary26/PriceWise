using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using PriceWise.Application.Abstractions;
using PriceWise.Application.Search;
using PriceWise.Domain;

namespace PriceWise.Infrastructure.Live;

/// <summary>
/// Live prices from Google, fetched through SerpApi (https://serpapi.com).
/// <para>
/// 1. <b>Google web search</b> first: for a specific product it returns the actual product pages of stores
///    (Flipkart, Amazon, Vijay Sales, ...) with the price, rating and stock Google shows under each result.
/// 2. <b>Google Shopping</b> only when the web search found no priced listing. Shopping covers more stores but
///    currently often returns unrelated "suggested" products, so it is the backup, not the default.
/// </para>
/// One search covers many stores, so this single source replaces an adapter per store.
/// </summary>
public sealed partial class SerpApiGoogleSource(HttpClient http, IOptions<SerpApiOptions> options, DailyQuota quota)
    : IPriceSource
{
    public const string Name = "Google";

    public string StoreName => Name;

    // A fresh search can take 5-15 seconds (two when the backup runs); SerpApi's cache answers repeats quickly.
    public TimeSpan Timeout => TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct)
    {
        var web = RelevanceFilter.Apply(query, ParseWebResults(await CallAsync("google", query, ct)));
        if (web.Count > 0 || !quota.HasRemaining)
        {
            return web;
        }

        return ParseShoppingResults(await CallAsync("google_shopping", query, ct), query);
    }

    /// <summary>One SerpApi search, counted against the daily limit. Failed calls are not counted.</summary>
    private async Task<JsonElement> CallAsync(string engine, string query, CancellationToken ct)
    {
        if (!quota.TryConsume())
        {
            throw new PriceSourceUnavailableException("Daily limit reached");
        }

        try
        {
            using var response = await http.GetAsync(BuildRequestUri(engine, query), ct);
            await using var body = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(body, cancellationToken: ct);

            if (!response.IsSuccessStatusCode)
            {
                throw new PriceSourceUnavailableException(DescribeFailure(response.StatusCode));
            }

            // SerpApi reports "no results" as an error message; that's a successful, empty search.
            if (GetString(json.RootElement, "error") is { } error &&
                !error.Contains("hasn't returned any results", StringComparison.OrdinalIgnoreCase))
            {
                throw new PriceSourceUnavailableException("Unavailable");
            }

            return json.RootElement.Clone();
        }
        catch
        {
            // SerpApi doesn't charge for failed searches, so neither do we.
            quota.Refund();
            throw;
        }
    }

    private string BuildRequestUri(string engine, string query)
    {
        var o = options.Value;
        var parameters = new Dictionary<string, string>
        {
            ["engine"] = engine,
            ["q"] = query,
            ["gl"] = o.Country,
            ["hl"] = o.Language,
            ["google_domain"] = o.GoogleDomain,
            ["api_key"] = o.ApiKey!,
        };
        return "search.json?" + string.Join('&', parameters.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    // Messages are shown to users, so they describe the problem without any request details.
    private static string DescribeFailure(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "API key rejected",
        HttpStatusCode.TooManyRequests => "Monthly limit reached",
        _ => "Unavailable",
    };

    /// <summary>
    /// Maps Google web results ("organic_results") to offers. Only results where Google shows a price (store
    /// product pages) are kept; reviews and videos have none and are skipped. Price trackers and comparison sites can
    /// show a price but sell nothing, so they are skipped too (see <see cref="IsNotAStore"/>).
    /// </summary>
    public static IReadOnlyList<Offer> ParseWebResults(JsonElement root)
    {
        if (!root.TryGetProperty("organic_results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var offers = new List<Offer>();
        foreach (var item in results.EnumerateArray())
        {
            var title = GetString(item, "title");
            var link = GetString(item, "link");
            if (string.IsNullOrWhiteSpace(title) || link is null || FindPriceFacts(item) is not { } facts
                || IsNotAStore(link, GetString(item, "source")))
            {
                continue;
            }

            var price = GetDecimal(facts, "price");
            if (price is null or <= 0)
            {
                continue;
            }

            var extensions = item.GetProperty("rich_snippet").EnumerateObject()
                .SelectMany(part => part.Value.TryGetProperty("extensions", out var e) && e.ValueKind == JsonValueKind.Array
                    ? e.EnumerateArray().Select(x => x.GetString() ?? "")
                    : [])
                .ToList();

            offers.Add(new Offer
            {
                Store = NormalizeStore(GetString(item, "source")),
                Title = CleanTitle(title),
                Price = price.Value,
                Url = link,
                ImageUrl = GetString(item, "thumbnail"),
                Rating = (double?)GetDecimal(facts, "rating"),
                ReviewCount = (int?)GetDecimal(facts, "reviews"),
                InStock = !extensions.Any(e => e.Contains("out of stock", StringComparison.OrdinalIgnoreCase)),
                Delivery = extensions.FirstOrDefault(e => e.Contains("delivery", StringComparison.OrdinalIgnoreCase)),
            });
        }

        return Deduplicate(offers);
    }

    /// <summary>Maps Google Shopping results ("shopping_results") to offers. Listings without a price are skipped.</summary>
    public static IReadOnlyList<Offer> ParseShoppingResults(JsonElement root, string query)
    {
        if (!root.TryGetProperty("shopping_results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var fallbackUrl = "https://www.google.co.in/search?tbm=shop&q=" + Uri.EscapeDataString(query);
        var offers = new List<Offer>();
        foreach (var item in results.EnumerateArray())
        {
            var title = GetString(item, "title");
            var price = GetDecimal(item, "extracted_price");
            if (string.IsNullOrWhiteSpace(title) || price is null or <= 0
                || IsNotAStore(GetString(item, "link"), GetString(item, "source")))
            {
                continue;
            }

            var oldPrice = GetDecimal(item, "extracted_old_price");
            offers.Add(new Offer
            {
                Store = NormalizeStore(GetString(item, "source")),
                Title = CleanTitle(title),
                Price = price.Value,
                Mrp = oldPrice > price ? oldPrice : null,
                Url = GetString(item, "link") ?? GetString(item, "product_link") ?? fallbackUrl,
                ImageUrl = GetString(item, "thumbnail"),
                Rating = (double?)GetDecimal(item, "rating"),
                ReviewCount = (int?)GetDecimal(item, "reviews"),
                Delivery = GetString(item, "delivery"),
            });
        }

        return Deduplicate(offers);
    }

    // Price trackers, comparison sites and deal forums show a price in Google results but sell nothing.
    private static readonly string[] NonStoreDomains =
    [
        "pricehistoryapp.com", "pricehistory.in", "pricehistory.app", "smartprix.com", "mysmartprice.com",
        "91mobiles.com", "pricebaba.com", "pricee.com", "compareraja.in", "buyhatke.com", "pricedekho.com",
        "gadgets360.com", "gadgetsnow.com", "desidime.com", "keepa.com", "camelcamelcamel.com", "pricetracker.in",
    ];

    // The same sites by name (Google Shopping gives a source name like "Smartprix", not always a link).
    private static readonly HashSet<string> NonStoreNames =
        NonStoreDomains.Select(d => d.Split('.')[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>True for a price tracker or comparison site, identified by its link or its source name.</summary>
    public static bool IsNotAStore(string? link, string? source)
    {
        if (Uri.TryCreate(link, UriKind.Absolute, out var uri))
        {
            var host = uri.Host.ToLowerInvariant();
            if (NonStoreDomains.Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        var name = new string((source ?? "").Split(" - ", 2)[0].Split('.')[0].Where(char.IsLetterOrDigit).ToArray());
        return NonStoreNames.Contains(name);
    }

    /// <summary>
    /// Store names as shoppers know them: "amazon.in", "Amazon.in" and "Amazon.in - Seller" all become "Amazon",
    /// "Samsung.com" becomes "Samsung". Empty becomes "Other store".
    /// </summary>
    public static string NormalizeStore(string? source)
    {
        var name = (source ?? "").Split(" - ", 2)[0].Trim();
        name = DomainSuffix().Replace(name, "");
        if (name.Length == 0)
        {
            return "Other store";
        }

        return char.IsLower(name[0]) ? char.ToUpperInvariant(name[0]) + name[1..] : name;
    }

    /// <summary>"Buy realme Buds T200x with 25dB ANC ..." becomes "realme Buds T200x with 25dB ANC".</summary>
    public static string CleanTitle(string title)
    {
        var cleaned = TrailingEllipsis().Replace(title.Trim(), "");
        cleaned = LeadingBuy().Replace(cleaned, "");
        cleaned = ShopSuffix().Replace(cleaned, "");
        return cleaned.TrimEnd(' ', ',', '-', '|', ':').Trim();
    }

    // The price facts Google shows under a result live in rich_snippet.top or rich_snippet.bottom.
    private static JsonElement? FindPriceFacts(JsonElement item)
    {
        if (!item.TryGetProperty("rich_snippet", out var snippet) || snippet.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var part in snippet.EnumerateObject())
        {
            if (part.Value.ValueKind == JsonValueKind.Object &&
                part.Value.TryGetProperty("detected_extensions", out var facts) &&
                facts.TryGetProperty("price", out _))
            {
                return facts;
            }
        }

        return null;
    }

    // Google sometimes lists the same store, price and title twice.
    private static List<Offer> Deduplicate(List<Offer> offers) =>
        offers.DistinctBy(o => (o.Store, o.Price, o.Title.ToLowerInvariant())).ToList();

    [GeneratedRegex(@"(\.(com|co|in|net|org|sa|ae))+$", RegexOptions.IgnoreCase)]
    private static partial Regex DomainSuffix();

    [GeneratedRegex(@"\s*(\.\.\.|…)$")]
    private static partial Regex TrailingEllipsis();

    [GeneratedRegex(@"^buy\s+", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingBuy();

    // "... Online at Best Price in India" and similar shop phrases at the end of a title.
    [GeneratedRegex(@"\s+(buy\s+)?(online\s+)?at\s+(the\s+)?(best|lowest)\s+price.*$", RegexOptions.IgnoreCase)]
    private static partial Regex ShopSuffix();

    private static string? GetString(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal? GetDecimal(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
            JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.Number,
                CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }
}
