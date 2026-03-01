using System.Globalization;
using System.Web;
using HtmlAgilityPack;
using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ImmoUnhinged.Infrastructure.Scraping;

/// <summary>
/// Chain of Responsibility: exact HTML-selector-based parser for known portal structures.
/// Fast and precise when the markup matches expectations. Signals "incomplete" by
/// returning a result with missing required fields, allowing the orchestrator
/// to forward to the LLM fallback.
/// </summary>
public sealed class ExactParsingStrategy : IPropertyPageParser
{
    private readonly ILogger<ExactParsingStrategy> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExactParsingStrategy"/> class.
    /// </summary>
    public ExactParsingStrategy(ILogger<ExactParsingStrategy> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<Result<RawPropertyData>> ParseAsync(
        string html,
        string sourceUrl,
        PropertySource source,
        RawPropertyData? partialResult = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var attributes = new List<ScrapedAttribute>();
            var imageUrls = new List<string>();

            // Extract title
            var title = ExtractText(doc.DocumentNode,
                "//h1 | //h2[contains(@class, 'title')] | //*[contains(@class, 'expose-title')]");

            if (string.IsNullOrWhiteSpace(title))
            {
                // Page title as last resort
                title = ExtractText(doc.DocumentNode, "//title");
            }

            if (!string.IsNullOrWhiteSpace(title))
            {
                attributes.Add(new ScrapedAttribute(
                    "title", title, AttributeDataType.String, AttributeSource.Scraped));
            }

            // Extract price
            var priceText = ExtractText(doc.DocumentNode,
                "//*[contains(@class, 'price') or contains(@class, 'preis') or contains(@class, 'kaufpreis')]" +
                " | //*[contains(text(), '€')]/ancestor::*[position()=1]");
            if (!string.IsNullOrWhiteSpace(priceText))
            {
                var price = ParseGermanPrice(priceText);
                if (price.HasValue)
                {
                    attributes.Add(new ScrapedAttribute(
                        "purchasePrice", price.Value.ToString(CultureInfo.InvariantCulture),
                        AttributeDataType.Decimal, AttributeSource.Scraped));
                }
            }

            // Extract living area
            var areaText = ExtractText(doc.DocumentNode,
                "//*[contains(@class, 'area') or contains(@class, 'flaeche') or contains(@class, 'wohnflaeche')]");
            if (!string.IsNullOrWhiteSpace(areaText))
            {
                var area = ParseGermanDecimal(areaText);
                if (area.HasValue)
                {
                    attributes.Add(new ScrapedAttribute(
                        "livingArea", area.Value.ToString(CultureInfo.InvariantCulture),
                        AttributeDataType.Decimal, AttributeSource.Scraped));
                }
            }

            // Extract rooms
            var roomsText = ExtractText(doc.DocumentNode,
                "//*[contains(@class, 'room') or contains(@class, 'zimmer')]");
            if (!string.IsNullOrWhiteSpace(roomsText))
            {
                var rooms = ParseGermanDecimal(roomsText);
                if (rooms.HasValue)
                {
                    attributes.Add(new ScrapedAttribute(
                        "rooms", rooms.Value.ToString(CultureInfo.InvariantCulture),
                        AttributeDataType.Decimal, AttributeSource.Scraped));
                }
            }

            // Extract location
            var locationText = ExtractText(doc.DocumentNode,
                "//*[contains(@class, 'location') or contains(@class, 'address') or contains(@class, 'ort')]");
            var (postalCode, city) = ParseLocation(locationText);

            // Extract images
            var imgNodes = doc.DocumentNode.SelectNodes("//img[@src or @data-src]");
            if (imgNodes is not null)
            {
                foreach (var img in imgNodes)
                {
                    var src = img.GetAttributeValue("data-src", null)
                        ?? img.GetAttributeValue("src", null);
                    if (!string.IsNullOrWhiteSpace(src)
                        && !src.Contains("placeholder", StringComparison.OrdinalIgnoreCase)
                        && !src.Contains("logo", StringComparison.OrdinalIgnoreCase)
                        && !src.Contains("icon", StringComparison.OrdinalIgnoreCase))
                    {
                        imageUrls.Add(src);
                    }
                }
            }

            // If we couldn't extract a title, the exact parser has failed
            if (string.IsNullOrWhiteSpace(title))
            {
                _logger.LogInformation("Exact parser: no title found — signaling incomplete");
                return Task.FromResult(
                    Result<RawPropertyData>.Failure("Exact parser: could not extract title"));
            }

            var result = new RawPropertyData(
                PortalId: ExtractPortalId(sourceUrl),
                Title: title,
                PostalCode: postalCode,
                City: city,
                PropertyType: PropertyType.Etw, // Default — refined by LLM if needed
                SourceUrl: sourceUrl,
                Attributes: attributes.AsReadOnly(),
                ImageUrls: imageUrls.AsReadOnly(),
                ParsingMethod: ParsingMethod.ExactParser);

            _logger.LogInformation(
                "Exact parser: extracted {AttrCount} attributes from {Url}",
                attributes.Count,
                sourceUrl);

            return Task.FromResult(Result<RawPropertyData>.Success(result));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Exact parser failed for {Url}", sourceUrl);
            return Task.FromResult(
                Result<RawPropertyData>.Failure($"Exact parser error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Checks whether a result from this parser is "complete enough" to skip the LLM.
    /// A result is complete if it has title, price, and area.
    /// </summary>
    public static bool IsComplete(RawPropertyData data)
    {
        var hasTitle = !string.IsNullOrWhiteSpace(data.Title);
        var hasPrice = data.Attributes.Any(a =>
            string.Equals(a.Key, "purchasePrice", StringComparison.OrdinalIgnoreCase));
        var hasArea = data.Attributes.Any(a =>
            string.Equals(a.Key, "livingArea", StringComparison.OrdinalIgnoreCase));

        return hasTitle && hasPrice && hasArea;
    }

    private static string ExtractText(HtmlNode context, string xpath)
    {
        var node = context.SelectSingleNode(xpath);
        return node is null
            ? string.Empty
            : HttpUtility.HtmlDecode(node.InnerText).Trim();
    }

    private static decimal? ParseGermanPrice(string text)
    {
        var cleaned = text
            .Replace("€", "", StringComparison.Ordinal)
            .Replace("EUR", "", StringComparison.OrdinalIgnoreCase)
            .Replace(".", "", StringComparison.Ordinal)
            .Replace(",", ".", StringComparison.Ordinal)
            .Trim();

        var numericPart = new string(cleaned.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());

        return decimal.TryParse(numericPart, NumberStyles.Any, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private static decimal? ParseGermanDecimal(string text)
    {
        var cleaned = text.Replace(",", ".", StringComparison.Ordinal).Trim();
        var numericPart = new string(cleaned.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());

        return decimal.TryParse(numericPart, NumberStyles.Any, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private static (string PostalCode, string City) ParseLocation(string? locationText)
    {
        if (string.IsNullOrWhiteSpace(locationText))
        {
            return ("00000", "Unknown");
        }

        var plzMatch = System.Text.RegularExpressions.Regex.Match(locationText, @"\b(\d{5})\b");
        var postalCode = plzMatch.Success ? plzMatch.Groups[1].Value : "00000";

        var city = plzMatch.Success
            ? locationText[(plzMatch.Index + plzMatch.Length)..].Trim().TrimStart(',').Trim()
            : locationText.Trim();

        return (postalCode, string.IsNullOrWhiteSpace(city) ? "Unknown" : city);
    }

    private static string? ExtractPortalId(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return segments.Length > 0 ? segments[^1] : null;
        }

        return null;
    }
}
