using ImmoUnhinged.Domain.Enums;

namespace ImmoUnhinged.Application.DTOs;

/// <summary>
/// Flat DTO representing a single scraped property listing.
/// </summary>
/// <param name="PortalId">External portal-specific listing identifier.</param>
/// <param name="Title">Listing title.</param>
/// <param name="PurchasePrice">Purchase price in EUR, if available.</param>
/// <param name="LivingArea">Living area in m², if available.</param>
/// <param name="Rooms">Number of rooms, if available.</param>
/// <param name="PostalCode">German postal code (PLZ).</param>
/// <param name="City">City name.</param>
/// <param name="PropertyType">Classified property type.</param>
/// <param name="ImageUrls">Listing image URLs.</param>
/// <param name="SourceUrl">Direct URL to the original listing.</param>
/// <param name="Attributes">Additional EAV-style attributes as key-value pairs.</param>
/// <param name="ParsingMethod">How this data was extracted (exact, LLM, or hybrid).</param>
public sealed record ScrapedPropertyDto(
    string? PortalId,
    string Title,
    decimal? PurchasePrice,
    decimal? LivingArea,
    decimal? Rooms,
    string PostalCode,
    string City,
    PropertyType PropertyType,
    IReadOnlyList<string> ImageUrls,
    string SourceUrl,
    IReadOnlyDictionary<string, string> Attributes,
    ParsingMethod ParsingMethod);
