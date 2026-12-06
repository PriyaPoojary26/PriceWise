namespace PriceWise.Infrastructure.Live;

/// <summary>
/// Settings from the "SerpApi" configuration section. The API key must never be committed: locally it lives in
/// user-secrets, and in production in the host's environment variables (SerpApi__ApiKey).
/// </summary>
public sealed class SerpApiOptions
{
    public string? ApiKey { get; set; }

    /// <summary>
    /// Most live searches per UTC day. The free plan allows about 250 searches a month, so 8 a day keeps the
    /// month safe even if someone keeps searching new terms. After the limit the app falls back to demo data.
    /// </summary>
    public int DailyLimit { get; set; } = 8;

    /// <summary>Google country code for results.</summary>
    public string Country { get; set; } = "in";

    public string Language { get; set; } = "en";

    public string GoogleDomain { get; set; } = "google.co.in";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
