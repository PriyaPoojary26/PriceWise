using PriceWise.Domain;

namespace PriceWise.Application.Abstractions;

/// <summary>
/// One online store (or a shopping API covering several). Each adapter returns offers in the common
/// <see cref="Offer"/> shape, so adding a new store means adding one class.
/// </summary>
public interface IPriceSource
{
    string StoreName { get; }

    /// <summary>
    /// Demo sources return simulated data. They are used only when no live source is configured, or when
    /// every live source fails (for example, when the free API quota is used up).
    /// </summary>
    bool IsDemo => false;

    /// <summary>How long a search may take before this source is skipped. Live APIs need longer than stores.</summary>
    TimeSpan Timeout => TimeSpan.FromSeconds(8);

    Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct);
}

/// <summary>
/// Thrown by a source with a reason that is safe to show to users, such as "Daily limit reached".
/// Never put secrets (API keys, URLs with keys) in the message.
/// </summary>
public sealed class PriceSourceUnavailableException(string reason, Exception? inner = null)
    : Exception(reason, inner);
