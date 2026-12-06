namespace PriceWise.Application.Search;

/// <summary>Settings from the "Search" configuration section.</summary>
public sealed class SearchOptions
{
    /// <summary>
    /// How long a search result is reused. Prices rarely change by the hour, and every cached search saves
    /// a call against the free API quota.
    /// </summary>
    public double CacheHours { get; set; } = 6;

    /// <summary>
    /// How long a demo fallback result is reused when live sources failed, so live data returns soon after
    /// the problem (such as a used-up daily quota) clears.
    /// </summary>
    public double FallbackCacheMinutes { get; set; } = 10;
}
