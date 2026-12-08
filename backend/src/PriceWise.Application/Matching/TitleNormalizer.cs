using System.Text.RegularExpressions;

namespace PriceWise.Application.Matching;

/// <summary>Turns store-specific product titles into comparable tokens.</summary>
public static partial class TitleNormalizer
{
    // Words that carry no identity: filler, generic product types, and colours (colour variants share a product).
    private static readonly HashSet<string> IgnoredWords =
    [
        "with", "and", "the", "for", "of", "in", "by", "new", "latest", "edition", "5g", "4g",
        "smartphone", "mobile", "phone", "laptop", "headphones", "headphone", "earbuds", "tablet",
        "smartwatch", "watch", "wireless", "bluetooth", "true",
        "black", "white", "blue", "green", "pink", "yellow", "red", "silver", "gold", "grey", "gray",
        "midnight", "starlight", "purple", "titanium", "natural", "graphite", "cream", "violet", "onyx",
        "obsidian", "silky", "bold",
        // Shop and search-result wording ("Buy ... Online at Best Price in India").
        "buy", "online", "at", "best", "price", "india", "offers",
    ];

    // Words that make a different product when only one title has them: model variants ("Galaxy S24" vs
    // "Galaxy S24 Ultra"), accessories ("iPhone 15" vs "iPhone 15 Case") and used stock.
    private static readonly HashSet<string> VariantWords =
    [
        "pro", "max", "ultra", "plus", "mini", "lite", "air", "fe", "neo", "se",
        "case", "cover", "charger", "cable", "adapter", "protector", "guard", "strap", "pouch",
        "refurbished", "renewed",
    ];

    [GeneratedRegex(@"(\d+)\s*(gb|tb|mm)\b")]
    private static partial Regex UnitRegex();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex(@"^\d+(gb|tb)$")]
    private static partial Regex StorageRegex();

    /// <summary>Lower-cased words with units joined ("128 GB" becomes "128gb"). Nothing is dropped.</summary>
    public static IReadOnlyList<string> Tokenize(string text)
    {
        var lowered = UnitRegex().Replace(text.ToLowerInvariant(), "$1$2");
        return NonAlphanumericRegex().Split(lowered).Where(t => t.Length > 0).ToList();
    }

    /// <summary>The identifying tokens of a title, in order, without filler words or colours.</summary>
    public static IReadOnlyList<string> KeyTokens(string title) =>
        Tokenize(title).Where(t => !IgnoredWords.Contains(t)).Distinct().ToList();

    /// <summary>
    /// True when a title contains every identifying word of a search. Words match by prefix ("galax" finds
    /// "galaxy"), and longer words may span a hyphen or space ("wh-1000xm5" finds "WH1000XM5").
    /// </summary>
    public static bool ContainsAll(IReadOnlyList<string> titleTokens, IReadOnlyList<string> searchKeyTokens)
    {
        var joined = string.Concat(titleTokens);
        return searchKeyTokens.All(q =>
            titleTokens.Any(t => t.StartsWith(q, StringComparison.Ordinal)) ||
            (q.Length >= 4 && joined.Contains(q, StringComparison.Ordinal)));
    }

    /// <summary>
    /// True when a search points at one model rather than describing a kind of product: it has a model code
    /// mixing letters and digits ("t200x", "s24", "1000xm5"), or it is a short name with a number ("iPhone 15",
    /// "Pixel 9"). "boAt smartwatch with 1.43 AMOLED display" only describes, so it is not a model.
    /// </summary>
    public static bool NamesAModel(IReadOnlyList<string> searchKeyTokens) =>
        searchKeyTokens.Any(t => t.Any(char.IsLetter) && t.Any(char.IsDigit)) ||
        (searchKeyTokens.Count <= 3 && searchKeyTokens.Any(t => t.All(char.IsDigit)));

    public static bool IsVariantWord(string token) => VariantWords.Contains(token);

    public static bool IsStorage(string token) => StorageRegex().IsMatch(token);
}
