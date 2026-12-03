namespace PriceWise.Domain;

/// <summary>A single store's listing for a product, normalized to a common shape.</summary>
public sealed record Offer
{
    public required string Store { get; init; }
    public required string Title { get; init; }
    public required decimal Price { get; init; }
    public decimal? Mrp { get; init; }
    public string Currency { get; init; } = "INR";
    public required string Url { get; init; }
    public string? Brand { get; init; }
    public string? Category { get; init; }
    public string? ImageUrl { get; init; }
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }
    public bool InStock { get; init; } = true;
    public string? Delivery { get; init; }
    public DateTimeOffset FetchedAt { get; init; } = DateTimeOffset.UtcNow;

    public decimal? DiscountPercent =>
        Mrp is > 0 && Mrp > Price ? Math.Round((Mrp.Value - Price) / Mrp.Value * 100, 0) : null;
}
