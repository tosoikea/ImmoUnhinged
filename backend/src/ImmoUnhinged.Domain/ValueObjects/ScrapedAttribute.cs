using ImmoUnhinged.Domain.Enums;

namespace ImmoUnhinged.Domain.ValueObjects;

/// <summary>
/// Immutable value object representing a single EAV attribute scraped from a property listing.
/// Carries the value, its data type, and provenance metadata.
/// </summary>
/// <param name="Key">Canonical attribute key (e.g. "purchasePrice", "livingArea").</param>
/// <param name="Value">String-encoded value, parsed according to <paramref name="DataType"/>.</param>
/// <param name="DataType">The semantic data type for parsing and validation.</param>
/// <param name="Source">How this attribute value was obtained.</param>
/// <param name="IsEstimate">Whether this value is an estimate (true) or verified (false).</param>
/// <param name="Reasoning">Optional justification for estimated or enriched values.</param>
public sealed record ScrapedAttribute(
    string Key,
    string Value,
    AttributeDataType DataType,
    AttributeSource Source,
    bool IsEstimate = false,
    string? Reasoning = null);
