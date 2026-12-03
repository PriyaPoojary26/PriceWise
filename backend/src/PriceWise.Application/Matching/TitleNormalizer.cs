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
    ];

    // Words that make a different model when only one title has them ("Galaxy S24" vs "Galaxy S24 Ultra").
    private static readonly HashSet<string> VariantWords =
        ["pro", "max", "ultra", "plus", "mini", "lite", "air", "fe", "neo", "se"];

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

    public static bool IsVariantWord(string token) => VariantWords.Contains(token);

    public static bool IsStorage(string token) => StorageRegex().IsMatch(token);
}
