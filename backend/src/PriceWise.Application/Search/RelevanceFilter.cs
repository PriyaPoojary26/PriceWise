using PriceWise.Application.Matching;
using PriceWise.Domain;

namespace PriceWise.Application.Search;

/// <summary>
/// Keeps only offers whose title contains every identifying word of the search, so a search for "iphone 15"
/// doesn't show other phones that a search API suggested alongside. Generic words ("headphones",
/// "smartphone") and colours are ignored, so "sony headphones" still finds "Sony WH-1000XM5".
/// </summary>
public static class RelevanceFilter
{
    public static IReadOnlyList<Offer> Apply(string query, IReadOnlyList<Offer> offers)
    {
        var queryTokens = TitleNormalizer.KeyTokens(query);
        if (queryTokens.Count == 0)
        {
            return offers;
        }

        return offers.Where(o => TitleNormalizer.ContainsAll(TitleNormalizer.Tokenize(o.Title), queryTokens)).ToList();
    }
}
