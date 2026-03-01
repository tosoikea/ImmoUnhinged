using ImmoUnhinged.Domain.Enums;

namespace ImmoUnhinged.Application.DTOs;

/// <summary>
/// Response DTO containing the results of a scraping operation.
/// </summary>
/// <param name="Properties">The scraped property listing summaries.</param>
/// <param name="TotalCount">Total number of properties found.</param>
/// <param name="SourcePortal">The portal that was scraped.</param>
/// <param name="ScrapedAt">UTC timestamp of the scrape operation.</param>
public sealed record ScrapeSearchUrlResponse(
    IReadOnlyList<ScrapedPropertyDto> Properties,
    int TotalCount,
    PropertySource SourcePortal,
    DateTime ScrapedAt);
