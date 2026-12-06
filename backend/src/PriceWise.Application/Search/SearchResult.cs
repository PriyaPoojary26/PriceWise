using System.Text.Json.Serialization;
using PriceWise.Domain;

namespace PriceWise.Application.Search;

// Serialized by name ("PriceLowToHigh"), so API docs and clients see names rather than numbers.
[JsonConverter(typeof(JsonStringEnumConverter<SortOption>))]
public enum SortOption
{
    Relevance,
    PriceLowToHigh,
    PriceHighToLow,
    Rating,
}

public sealed record SourceStatus(string Store, bool Succeeded, int OfferCount, long ElapsedMs, string? Error = null);

public sealed record SearchResult
{
    public required string Query { get; init; }
    public required IReadOnlyList<Product> Products { get; init; }
    public required IReadOnlyList<SourceStatus> Sources { get; init; }
    public DateTimeOffset FetchedAt { get; init; }
    public bool FromCache { get; init; }

    /// <summary>True when results are simulated because no live source answered.</summary>
    public bool IsDemo { get; init; }
}
