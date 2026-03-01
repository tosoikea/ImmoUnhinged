using ImmoUnhinged.Application.DTOs;
using ImmoUnhinged.Domain.Common;

namespace ImmoUnhinged.Application.Interfaces;

/// <summary>
/// Orchestrates scraping operations by resolving the correct portal adapter
/// and mapping results to API-ready DTOs.
/// </summary>
public interface IScrapingService
{
    /// <summary>
    /// Scrapes property listings from the given search URL.
    /// Automatically resolves the correct portal adapter based on URL pattern matching.
    /// </summary>
    /// <param name="request">The scrape request containing the search URL.</param>
    /// <param name="cancellationToken">Cancellation token for cooperative cancellation.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the scraping response on success,
    /// or an error message on failure.
    /// </returns>
    Task<Result<ScrapeSearchUrlResponse>> ScrapeAsync(
        ScrapeSearchUrlRequest request,
        CancellationToken cancellationToken = default);
}
