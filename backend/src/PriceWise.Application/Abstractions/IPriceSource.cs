using PriceWise.Domain;

namespace PriceWise.Application.Abstractions;

/// <summary>
/// One online store (or a shopping API covering several). Each adapter returns offers in the common
/// <see cref="Offer"/> shape, so adding a new store means adding one class.
/// </summary>
public interface IPriceSource
{
    string StoreName { get; }

    Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct);
}
