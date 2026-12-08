using PriceWise.Domain;

namespace PriceWise.Application.Matching;

/// <summary>
/// Groups offers from different stores that describe the same product.
/// Each store words titles differently ("Apple iPhone 15 (128 GB) - Black" vs "APPLE iPhone 15 (Black, 128 GB)"),
/// so we compare token sets with Jaccard similarity, plus two hard rules that similarity alone gets wrong:
/// different storage sizes, or a variant word like "Pro"/"Ultra" on only one side, mean different products.
/// </summary>
public sealed class ProductMatcher
{
    public const double SimilarityThreshold = 0.6;

    /// <summary>
    /// Groups offers into products. When the search names a model, two titles that both contain every word of
    /// the search (and don't conflict) are the same product even if their marketing text differs, e.g.
    /// "realme Buds T200x with 25dB ANC" and "realme Buds T200x True Wireless Earbuds with 12.4mm drivers".
    /// A descriptive search ("boAt smartwatch with 1.43 AMOLED display") matches many different models, so
    /// those are grouped by title similarity only.
    /// </summary>
    public IReadOnlyList<Product> Group(IEnumerable<Offer> offers, string? query = null)
    {
        var searchTokens = query is null ? [] : TitleNormalizer.KeyTokens(query);
        if (!TitleNormalizer.NamesAModel(searchTokens))
        {
            searchTokens = [];
        }
        var clusters = new List<Cluster>();

        foreach (var offer in offers)
        {
            var tokens = TitleNormalizer.KeyTokens(offer.Title);
            var tokenSet = tokens.ToHashSet();
            var anchored = searchTokens.Count > 0 && TitleNormalizer.ContainsAll(tokens, searchTokens);

            var match = clusters
                .Where(c => !Conflicts(c.TokenSet, tokenSet))
                .Select(c => (Cluster: c, Score: anchored && c.Anchored ? 1 : Jaccard(c.TokenSet, tokenSet)))
                .Where(x => x.Score >= SimilarityThreshold)
                .OrderByDescending(x => x.Score)
                .Select(x => x.Cluster)
                .FirstOrDefault();

            if (match is null)
            {
                clusters.Add(new Cluster(tokens, tokenSet, anchored, [offer]));
            }
            else
            {
                match.Offers.Add(offer);
            }
        }

        return clusters.Select(ToProduct).ToList();
    }

    public static double Jaccard(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        if (a.Count == 0 && b.Count == 0)
        {
            return 1;
        }

        var intersection = a.Count(b.Contains);
        return (double)intersection / (a.Count + b.Count - intersection);
    }

    public static bool Conflicts(IReadOnlySet<string> a, IReadOnlySet<string> b)
    {
        var storageA = a.Where(TitleNormalizer.IsStorage).ToHashSet();
        var storageB = b.Where(TitleNormalizer.IsStorage).ToHashSet();
        if (storageA.Count > 0 && storageB.Count > 0 && !storageA.IsSubsetOf(storageB) && !storageB.IsSubsetOf(storageA))
        {
            return true;
        }

        return a.Except(b).Concat(b.Except(a)).Any(TitleNormalizer.IsVariantWord);
    }

    private static Product ToProduct(Cluster cluster)
    {
        var first = cluster.Offers[0];
        return new Product
        {
            Id = string.Join('-', cluster.Tokens),
            Title = cluster.Offers.MinBy(o => o.Title.Length)!.Title,
            Brand = first.Brand,
            Category = first.Category,
            ImageUrl = cluster.Offers.Select(o => o.ImageUrl).FirstOrDefault(u => u is not null),
            Offers = cluster.Offers.OrderBy(o => o.Price).ToList(),
        };
    }

    private sealed record Cluster(IReadOnlyList<string> Tokens, HashSet<string> TokenSet, bool Anchored, List<Offer> Offers);
}
