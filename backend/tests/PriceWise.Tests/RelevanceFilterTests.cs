using PriceWise.Application.Search;
using PriceWise.Domain;

namespace PriceWise.Tests;

public class RelevanceFilterTests
{
    private static Offer OfferTitled(string title) => new() { Store = "Shop", Title = title, Price = 1, Url = "https://x" };

    private static IReadOnlyList<string> Kept(string query, params string[] titles) =>
        RelevanceFilter.Apply(query, titles.Select(OfferTitled).ToList()).Select(o => o.Title).ToList();

    [Fact]
    public void Drops_suggested_products_that_do_not_match_the_search()
    {
        var kept = Kept("iphone 15", "Apple iPhone 15 (128 GB) - Black", "Samsung Galaxy S24 FE 5G", "Apple iPhone 13");

        Assert.Equal(["Apple iPhone 15 (128 GB) - Black"], kept);
    }

    [Fact]
    public void Generic_words_in_the_search_are_not_required()
    {
        Assert.Single(Kept("sony headphones", "Sony WH-1000XM5 Wireless Noise Cancelling"));
    }

    [Theory]
    [InlineData("wh-1000xm5", "Sony WH1000XM5")]
    [InlineData("wh1000xm5", "Sony WH-1000XM5")]
    [InlineData("galax", "Samsung Galaxy S24")]
    public void Matches_across_hyphens_and_partial_words(string query, string title)
    {
        Assert.Single(Kept(query, title));
    }

    [Fact]
    public void A_search_of_only_generic_words_keeps_everything()
    {
        Assert.Equal(2, Kept("smartphone", "Pixel 8a", "Nothing Phone 3").Count);
    }
}
