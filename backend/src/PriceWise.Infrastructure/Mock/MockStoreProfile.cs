namespace PriceWise.Infrastructure.Mock;

/// <summary>How one mock store behaves: its title style, pricing spread, delivery text and speed.</summary>
public sealed record MockStoreProfile(
    string Name,
    Func<CatalogItem, string> FormatTitle,
    string SearchUrl,
    decimal MinPriceFactor,
    decimal MaxPriceFactor,
    string Delivery,
    int LatencyMs)
{
    public static readonly IReadOnlyList<MockStoreProfile> All =
    [
        new("Amazon",
            i => $"{i.Brand} {i.Name}{(i.Variant is null ? "" : $" ({i.Variant})")} - {i.Color}",
            "https://www.amazon.in/s?k={0}", -0.03m, 0.04m, "Free delivery by tomorrow", 250),
        new("Flipkart",
            i => $"{i.Brand.ToUpperInvariant()} {i.Name} ({i.Color}{(i.Variant is null ? "" : $", {i.Variant}")})",
            "https://www.flipkart.com/search?q={0}", -0.05m, 0.03m, "Delivery in 2 days", 300),
        new("Croma",
            i => $"{i.Brand} {i.Name} {i.Kind}{(i.Variant is null ? "" : $" ({i.Variant.Replace(" ", "")})")} {i.Color}",
            "https://www.croma.com/searchB?q={0}", -0.01m, 0.06m, "Store pickup available", 400),
        new("Reliance Digital",
            i => $"{i.Brand} {i.Name}{(i.Variant is null ? "" : $", {i.Variant}")}, {i.Color}",
            "https://www.reliancedigital.in/search?q={0}", -0.02m, 0.05m, "Delivery in 3-5 days", 350),
    ];
}
