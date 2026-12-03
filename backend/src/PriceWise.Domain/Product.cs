namespace PriceWise.Domain;

/// <summary>One real-world product, with the offers every store has for it.</summary>
public sealed record Product
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Brand { get; init; }
    public string? Category { get; init; }
    public string? ImageUrl { get; init; }
    public List<Offer> Offers { get; init; } = [];

    /// <summary>Cheapest in-stock offer, or the cheapest overall if nothing is in stock.</summary>
    public Offer? BestOffer =>
        Offers.Where(o => o.InStock).MinBy(o => o.Price) ?? Offers.MinBy(o => o.Price);

    public decimal? LowestPrice => BestOffer?.Price;

    public decimal? HighestPrice => Offers.Count == 0 ? null : Offers.Max(o => o.Price);

    /// <summary>How much the user saves by buying from the cheapest store instead of the dearest.</summary>
    public decimal? Savings => HighestPrice - LowestPrice;

    public double? AverageRating
    {
        get
        {
            var ratings = Offers.Where(o => o.Rating is not null).Select(o => o.Rating!.Value).ToList();
            return ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1);
        }
    }
}
