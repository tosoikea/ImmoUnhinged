using ImmoUnhinged.Domain.Enums;

namespace ImmoUnhinged.Domain.ValueObjects;

/// <summary>
/// Immutable value object representing normalized property data scraped from any portal.
/// This is the canonical output of all <see cref="ImmoUnhinged.Domain.Interfaces.IScrapingAdapter"/> implementations.
/// </summary>
/// <param name="PortalId">External portal-specific listing identifier (for deduplication).</param>
/// <param name="Title">Listing title / exposé headline.</param>
/// <param name="PostalCode">German postal code (PLZ, 5 digits).</param>
/// <param name="City">City name.</param>
/// <param name="PropertyType">The classified property type.</param>
/// <param name="SourceUrl">Direct URL to the original listing.</param>
/// <param name="Attributes">EAV-style attributes with full provenance metadata.</param>
/// <param name="ImageUrls">Listing image URLs (may be empty).</param>
/// <param name="ParsingMethod">How this data was extracted (exact, LLM, or hybrid).</param>
/// <param name="RawHtml">Raw page HTML for future parser optimization. Null if not stored.</param>
public sealed record RawPropertyData(
    string? PortalId,
    string Title,
    string PostalCode,
    string City,
    PropertyType PropertyType,
    string SourceUrl,
    IReadOnlyList<ScrapedAttribute> Attributes,
    IReadOnlyList<string> ImageUrls,
    ParsingMethod ParsingMethod = ParsingMethod.ExactParser,
    string? RawHtml = null);
