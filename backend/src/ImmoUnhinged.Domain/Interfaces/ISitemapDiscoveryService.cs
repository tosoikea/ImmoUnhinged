using ImmoUnhinged.Domain.Common;

namespace ImmoUnhinged.Domain.Interfaces;

/// <summary>
/// Discovers property listing URLs from a portal's sitemap chain.
/// Flow: robots.txt → sitemap index → property sub-sitemaps → individual property URLs.
/// </summary>
public interface ISitemapDiscoveryService
{
    /// <summary>
    /// Discovers property listing URLs from the given portal base URL.
    /// </summary>
    /// <param name="portalBaseUrl">The portal's base URL (e.g. "https://kensington-international.com").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the discovered property URLs on success,
    /// or an error message on failure.
    /// </returns>
    Task<Result<IReadOnlyList<string>>> DiscoverPropertyUrlsAsync(
        string portalBaseUrl,
        CancellationToken cancellationToken = default);
}
