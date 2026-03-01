namespace ImmoUnhinged.Application.DTOs;

/// <summary>
/// Request DTO for triggering a scrape operation on a portal search URL.
/// </summary>
/// <param name="SearchUrl">The portal search URL to scrape (e.g. a Kensington or ImmoScout search page).</param>
public sealed record ScrapeSearchUrlRequest(string SearchUrl);
