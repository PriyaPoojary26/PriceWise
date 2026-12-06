using PriceWise.Application.Matching;
using PriceWise.Domain;

namespace PriceWise.Tests;

public class ProductMatcherTests
{
    private readonly ProductMatcher _matcher = new();

    [Fact]
    public void Same_product_worded_differently_by_each_store_is_grouped()
    {
        var products = _matcher.Group(
        [
            Offer("Amazon", "Apple iPhone 15 (128 GB) - Black", 69_499),
            Offer("Flipkart", "APPLE iPhone 15 (Black, 128 GB)", 68_999),
            Offer("Croma", "Apple iPhone 15 Smartphone (128GB) Black", 71_299),
            Offer("Reliance Digital", "Apple iPhone 15, 128 GB, Black", 70_499),
        ]);

        var product = Assert.Single(products);
        Assert.Equal(4, product.Offers.Count);
        Assert.Equal("apple-iphone-15-128gb", product.Id);
    }

    [Fact]
    public void Different_storage_sizes_are_different_products()
    {
        var products = _matcher.Group(
        [
            Offer("Amazon", "Apple iPhone 15 (128 GB) - Black", 69_499),
            Offer("Flipkart", "APPLE iPhone 15 (Black, 256 GB)", 79_999),
        ]);

        Assert.Equal(2, products.Count);
    }

    [Fact]
    public void A_variant_word_on_one_side_means_a_different_model()
    {
        var products = _matcher.Group(
        [
            Offer("Amazon", "Samsung Galaxy S24 (256 GB) - Onyx Black", 64_999),
            Offer("Flipkart", "SAMSUNG Galaxy S24 Ultra (Titanium Gray, 256 GB)", 109_999),
        ]);

        Assert.Equal(2, products.Count);
    }

    [Fact]
    public void Best_offer_is_the_cheapest_in_stock_offer()
    {
        var product = Assert.Single(_matcher.Group(
        [
            Offer("Amazon", "Sony WH-1000XM5 - Black", 26_990),
            Offer("Flipkart", "SONY WH-1000XM5 (Black)", 25_499, inStock: false),
            Offer("Croma", "Sony WH-1000XM5 Wireless Headphones Black", 26_490),
        ]));

        Assert.Equal("Croma", product.BestOffer!.Store);
        Assert.Equal(26_490, product.LowestPrice);
        Assert.Equal(26_990 - 26_490, product.Savings);
    }

    [Fact]
    public void Titles_with_different_marketing_text_group_when_both_contain_the_search()
    {
        var offers = new[]
        {
            Offer("Flipkart", "realme Buds T200x with 25dB ANC,12.4mm Dynamic", 1_598),
            Offer("Vijay Sales", "realme Buds T200x True Wireless Earbuds with 12.4mm Bass Drivers Quad Mic", 1_899),
            Offer("Zepto", "realme Buds T200x Moonlight White", 1_899),
        };

        Assert.Equal(3, _matcher.Group(offers).Count); // too different without the search to anchor them
        Assert.Equal(3, Assert.Single(_matcher.Group(offers, "realme Buds T200x")).Offers.Count);
    }

    [Fact]
    public void Accessories_and_variants_stay_separate_even_when_they_contain_the_search()
    {
        var products = _matcher.Group(
        [
            Offer("Amazon", "Samsung Galaxy S24 5G", 64_999),
            Offer("Flipkart", "Samsung Galaxy S24 FE 5G", 39_999),
            Offer("Croma", "Samsung Galaxy S24 Back Case Cover", 499),
        ], "galaxy s24");

        Assert.Equal(3, products.Count);
    }

    private static Offer Offer(string store, string title, decimal price, bool inStock = true) => new()
    {
        Store = store,
        Title = title,
        Price = price,
        Url = "https://example.com",
        InStock = inStock,
    };
}
