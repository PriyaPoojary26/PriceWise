namespace PriceWise.Infrastructure.Mock;

/// <summary>A demo product. Each mock store words its title differently and prices it a little differently.</summary>
public sealed record CatalogItem(
    string Brand,
    string Name,
    string? Variant,
    string Color,
    string Kind,
    string Category,
    decimal BasePrice,
    decimal Mrp,
    double Rating,
    int ReviewCount);

/// <summary>Demo catalog so the app works with no API keys. Prices are illustrative only.</summary>
public static class MockCatalog
{
    public static readonly IReadOnlyList<CatalogItem> Items =
    [
        new("Apple", "iPhone 15", "128 GB", "Black", "Smartphone", "Mobiles", 69900, 79900, 4.6, 48213),
        new("Apple", "iPhone 15", "256 GB", "Black", "Smartphone", "Mobiles", 79900, 89900, 4.6, 12904),
        new("Apple", "iPhone 15 Pro", "128 GB", "Natural Titanium", "Smartphone", "Mobiles", 119900, 134900, 4.7, 8731),
        new("Samsung", "Galaxy S24", "256 GB", "Onyx Black", "Smartphone", "Mobiles", 64999, 89999, 4.4, 15620),
        new("Samsung", "Galaxy S24 Ultra", "256 GB", "Titanium Gray", "Smartphone", "Mobiles", 109999, 134999, 4.5, 9877),
        new("OnePlus", "12", "256 GB", "Silky Black", "Smartphone", "Mobiles", 59999, 64999, 4.5, 21045),
        new("Google", "Pixel 8a", "128 GB", "Obsidian", "Smartphone", "Mobiles", 39999, 52999, 4.3, 6402),
        new("Samsung", "Galaxy Tab S9 FE", "128 GB", "Gray", "Tablet", "Tablets", 29999, 44999, 4.3, 7310),
        new("Apple", "MacBook Air M3 13-inch", "8 GB RAM, 256 GB SSD", "Midnight", "Laptop", "Laptops", 104900, 114900, 4.7, 3188),
        new("Sony", "WH-1000XM5", null, "Black", "Wireless Headphones", "Audio", 26990, 34990, 4.5, 11872),
        new("Apple", "AirPods Pro (2nd Gen)", null, "White", "Earbuds", "Audio", 20900, 24900, 4.6, 30561),
        new("boAt", "Airdopes 141", null, "Bold Black", "Earbuds", "Audio", 1099, 4490, 4.0, 402117),
        new("Apple", "Watch SE (2nd Gen) GPS 40mm", null, "Midnight", "Smartwatch", "Wearables", 24900, 29900, 4.5, 5419),
    ];
}
