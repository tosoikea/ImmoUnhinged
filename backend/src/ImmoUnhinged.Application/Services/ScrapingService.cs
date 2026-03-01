using ImmoUnhinged.Application.DTOs;
using ImmoUnhinged.Application.Interfaces;
using ImmoUnhinged.Application.Mappers;
using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Interfaces;

namespace ImmoUnhinged.Application.Services;

/// <summary>
/// Orchestrates scraping operations by resolving the correct portal adapter
/// via the Strategy pattern and mapping results to API-ready DTOs.
/// </summary>
public sealed class ScrapingService : IScrapingService
{
    private readonly IEnumerable<IScrapingAdapter> _adapters;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScrapingService"/> class.
    /// </summary>
    /// <param name="adapters">All registered scraping adapters (one per portal).</param>
    public ScrapingService(IEnumerable<IScrapingAdapter> adapters)
    {
        _adapters = adapters;
    }

    /// <inheritdoc />
    public async Task<Result<ScrapeSearchUrlResponse>> ScrapeAsync(
        ScrapeSearchUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.SearchUrl))
        {
            return Result<ScrapeSearchUrlResponse>.Failure(
                "Search URL must not be empty.");
        }

        var adapter = _adapters.FirstOrDefault(a => a.CanHandle(request.SearchUrl));

        if (adapter is null)
        {
            return Result<ScrapeSearchUrlResponse>.Failure(
                $"No scraping adapter found for URL: {request.SearchUrl}. " +
                "Supported portals: ImmoScout24, Kensington, Immowelt, Kleinanzeigen.");
        }

        var scrapeResult = await adapter.ScrapeAsync(
            request.SearchUrl,
            cancellationToken).ConfigureAwait(false);

        return scrapeResult.Match(
            onSuccess: rawProperties =>
            {
                var dtos = RawPropertyDataMapper.ToDtoList(rawProperties);

                var response = new ScrapeSearchUrlResponse(
                    Properties: dtos,
                    TotalCount: dtos.Count,
                    SourcePortal: adapter.Source,
                    ScrapedAt: DateTime.UtcNow);

                return Result<ScrapeSearchUrlResponse>.Success(response);
            },
            onFailure: error => Result<ScrapeSearchUrlResponse>.Failure(error));
    }
}
