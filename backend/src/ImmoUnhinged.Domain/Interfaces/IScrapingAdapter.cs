using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.ValueObjects;

namespace ImmoUnhinged.Domain.Interfaces;

/// <summary>
/// Strategy: portal-specific scraping adapter that normalizes raw HTML/API data
/// into canonical <see cref="RawPropertyData"/> objects.
/// Each supported portal (ImmoScout24, Kensington, Immowelt, etc.) implements
/// this interface with its own parsing logic.
/// </summary>
/// <remarks>
/// Convention: new portals get a new adapter implementation — never add conditional
/// branches to an existing adapter. Adapters live in the Infrastructure layer.
/// </remarks>
public interface IScrapingAdapter
{
    /// <summary>Gets the portal source this adapter handles.</summary>
    PropertySource Source { get; }

    /// <summary>
    /// Determines whether this adapter can handle the given search URL.
    /// </summary>
    /// <param name="url">The user-provided search URL to evaluate.</param>
    /// <returns><c>true</c> if this adapter recognises the URL pattern; otherwise <c>false</c>.</returns>
    bool CanHandle(string url);

    /// <summary>
    /// Scrapes property listings from the given search URL and returns normalised data.
    /// </summary>
    /// <param name="searchUrl">The portal search URL to scrape.</param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the list of scraped properties on success,
    /// or an error message on failure.
    /// </returns>
    Task<Result<IReadOnlyList<RawPropertyData>>> ScrapeAsync(
        string searchUrl,
        CancellationToken cancellationToken = default);
}
