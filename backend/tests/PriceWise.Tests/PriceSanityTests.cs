using PriceWise.Application.Search;
using PriceWise.Domain;

namespace PriceWise.Tests;

public class PriceSanityTests
{
    private static Product ProductWith(params decimal[] prices) => new()
    {
        Id = "p",
        Title = "Sony WH-1000XM5",
        Offers = prices.Select((price, i) => new Offer { Store = $"Store {i}", Title = "Sony WH-1000XM5", Price = price, Url = "https://x" }).ToList(),
    };

    [Fact]
    public void A_price_far_below_the_others_is_dropped()
    {
        var product = Assert.Single(PriceSanity.RemoveOutliers([ProductWith(198, 23_242, 28_990)]));

        Assert.Equal([23_242m, 28_990m], product.Offers.Select(o => o.Price));
        Assert.Equal(23_242, product.LowestPrice);
    }

    [Fact]
    public void A_two_offer_product_with_an_absurd_price_keeps_the_real_one()
    {
        var product = Assert.Single(PriceSanity.RemoveOutliers([ProductWith(198, 23_242)]));

        Assert.Equal([23_242m], product.Offers.Select(o => o.Price));
    }

    [Fact]
    public void Normal_price_differences_are_kept()
    {
        var product = Assert.Single(PriceSanity.RemoveOutliers([ProductWith(15_999, 22_990, 29_990, 33_090)]));

        Assert.Equal(4, product.Offers.Count);
    }
}
