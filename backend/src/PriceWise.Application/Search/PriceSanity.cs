using PriceWise.Domain;

namespace PriceWise.Application.Search;

/// <summary>
/// Drops offers whose price is far from the others for the same product. Search snippets sometimes show a
/// monthly EMI, an accessory or a typo as "the price" (e.g. ₹198 for ₹23,000 headphones), and one such offer
/// would otherwise become the "best deal".
/// </summary>
public static class PriceSanity
{
    // Real price differences between stores are rarely more than about 2x, so 3x either way is clearly wrong.
    private const decimal MaxRatio = 3m;

    public static IReadOnlyList<Product> RemoveOutliers(IReadOnlyList<Product> products) =>
        products.Select(p => p.Offers.Count < 2 ? p : p with { Offers = Keep(p.Offers) }).ToList();

    private static List<Offer> Keep(List<Offer> offers)
    {
        var median = Median(offers.Select(o => o.Price));
        var kept = offers.Where(o => o.Price * MaxRatio >= median && o.Price <= median * MaxRatio).ToList();
        return kept.Count > 0 ? kept : offers;
    }

    private static decimal Median(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
