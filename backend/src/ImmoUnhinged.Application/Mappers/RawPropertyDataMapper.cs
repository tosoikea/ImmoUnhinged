using ImmoUnhinged.Application.DTOs;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.ValueObjects;

namespace ImmoUnhinged.Application.Mappers;

/// <summary>
/// Maps between <see cref="RawPropertyData"/> domain value objects
/// and <see cref="ScrapedPropertyDto"/> API DTOs.
/// </summary>
public static class RawPropertyDataMapper
{
    /// <summary>
    /// Maps a domain <see cref="RawPropertyData"/> to a flat <see cref="ScrapedPropertyDto"/>.
    /// Extracts well-known numeric attributes (purchasePrice, livingArea, rooms) into typed fields.
    /// </summary>
    /// <param name="raw">The raw scraped property data.</param>
    /// <returns>A flattened DTO suitable for API responses.</returns>
    public static ScrapedPropertyDto ToDto(RawPropertyData raw)
    {
        var purchasePrice = TryGetDecimalAttribute(raw.Attributes, "purchasePrice");
        var livingArea = TryGetDecimalAttribute(raw.Attributes, "livingArea");
        var rooms = TryGetDecimalAttribute(raw.Attributes, "rooms");

        var attributes = raw.Attributes
            .ToDictionary(a => a.Key, a => a.Value);

        return new ScrapedPropertyDto(
            PortalId: raw.PortalId,
            Title: raw.Title,
            PurchasePrice: purchasePrice,
            LivingArea: livingArea,
            Rooms: rooms,
            PostalCode: raw.PostalCode,
            City: raw.City,
            PropertyType: raw.PropertyType,
            ImageUrls: raw.ImageUrls,
            SourceUrl: raw.SourceUrl,
            Attributes: attributes,
            ParsingMethod: raw.ParsingMethod);
    }

    /// <summary>
    /// Maps a list of <see cref="RawPropertyData"/> to a list of <see cref="ScrapedPropertyDto"/>.
    /// </summary>
    public static IReadOnlyList<ScrapedPropertyDto> ToDtoList(IReadOnlyList<RawPropertyData> rawList) =>
        rawList.Select(ToDto).ToList().AsReadOnly();

    private static decimal? TryGetDecimalAttribute(
        IReadOnlyList<ScrapedAttribute> attributes,
        string key)
    {
        var attr = attributes.FirstOrDefault(a =>
            string.Equals(a.Key, key, StringComparison.OrdinalIgnoreCase));

        if (attr is null)
        {
            return null;
        }

        return decimal.TryParse(
            attr.Value,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var result)
            ? result
            : null;
    }
}
