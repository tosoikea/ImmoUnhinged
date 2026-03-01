using System.Text.Json;
using Mscc.GenerativeAI;
using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Domain.ValueObjects;
using ImmoUnhinged.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ImmoUnhinged.Infrastructure.Scraping;

/// <summary>
/// Chain of Responsibility: LLM-based parser using Google Gemini 2.5 Flash.
/// Evaluates whether a page is a property listing and extracts all findable
/// attributes as structured data.
/// </summary>
/// <remarks>
/// This is the universal fallback — works for any portal without custom selectors.
/// Accepts optional partial results from exact parsers to fill gaps.
/// </remarks>
public sealed class GeminiParsingStrategy : IPropertyPageParser
{
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiParsingStrategy> _logger;

    private const string SystemPrompt = """
        You are a real-estate data extraction assistant. You will receive the HTML content of a web page.

        Your task:
        1. Determine if this page is a real-estate property listing (a specific property for sale or rent).
        2. If YES, extract ALL findable attributes into the JSON schema below.
        3. If NO, respond with: {"isPropertyListing": false}

        RULES:
        - Extract prices as plain numbers WITHOUT currency symbols or thousand separators (e.g., 385000, not "385.000 €")
        - Extract areas as plain decimal numbers in m² (e.g., 85.5, not "85,5 m²")
        - Use "." as decimal separator, never ","
        - Classify propertyType as one of: "Etw" (apartment), "Efh" (house), "Mfh" (multi-family), "Grundstueck" (land)
        - Extract the 5-digit German postal code (PLZ) if visible
        - Extract ALL additional attributes you can find (energy class, floor, year built, garage, balcony, etc.)
        - For additional attributes, use camelCase keys (e.g., "energyClass", "yearBuilt", "numberOfFloors")
        - If a partial result is provided, fill in ONLY the missing fields — do not overwrite existing values

        JSON Schema:
        {
          "isPropertyListing": true,
          "title": "string",
          "postalCode": "string (5 digits)",
          "city": "string",
          "propertyType": "Etw|Efh|Mfh|Grundstueck",
          "purchasePrice": number | null,
          "livingArea": number | null,
          "rooms": number | null,
          "imageUrls": ["string"],
          "additionalAttributes": {
            "key": "value"
          }
        }

        Respond with ONLY the JSON object, no markdown fences, no explanation.
        """;

    /// <summary>
    /// Initializes a new instance of the <see cref="GeminiParsingStrategy"/> class.
    /// </summary>
    public GeminiParsingStrategy(
        IOptions<GeminiOptions> options,
        ILogger<GeminiParsingStrategy> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<RawPropertyData>> ParseAsync(
        string html,
        string sourceUrl,
        PropertySource source,
        RawPropertyData? partialResult = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return Result<RawPropertyData>.Failure(
                "Gemini API key is not configured. Set 'Gemini:ApiKey' in appsettings.json.");
        }

        try
        {
            var googleAi = new GoogleAI(apiKey: _options.ApiKey);
            var model = googleAi.GenerativeModel(model: _options.Model);

            var userPrompt = BuildUserPrompt(html, sourceUrl, partialResult);
            var fullPrompt = $"{SystemPrompt}\n\n---\n\n{userPrompt}";

            _logger.LogInformation(
                "Sending page to Gemini ({Model}) for parsing: {Url}",
                _options.Model,
                sourceUrl);

            var response = await model.GenerateContent(fullPrompt)
                .ConfigureAwait(false);

            var jsonText = response?.Text?.Trim();

            if (string.IsNullOrWhiteSpace(jsonText))
            {
                return Result<RawPropertyData>.Failure("Gemini returned empty response.");
            }

            // Strip markdown fences if present
            jsonText = StripMarkdownFences(jsonText);

            return ParseGeminiResponse(jsonText, sourceUrl, source, html, partialResult);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Gemini parsing failed for {Url}", sourceUrl);
            return Result<RawPropertyData>.Failure($"Gemini parsing failed: {ex.Message}");
        }
    }

    private static string BuildUserPrompt(
        string html,
        string sourceUrl,
        RawPropertyData? partialResult)
    {
        var prompt = $"URL: {sourceUrl}\n\nHTML Content:\n{TruncateHtml(html)}";

        if (partialResult is not null)
        {
            prompt += $"\n\nPartial result from exact parser (fill in missing fields only):\n" +
                      $"Title: {partialResult.Title}\n" +
                      $"PostalCode: {partialResult.PostalCode}\n" +
                      $"City: {partialResult.City}\n" +
                      $"Attributes: {string.Join(", ", partialResult.Attributes.Select(a => $"{a.Key}={a.Value}"))}";
        }

        return prompt;
    }

    private static string TruncateHtml(string html)
    {
        // Gemini 2.5 Flash has a large context window, but we should still be
        // reasonable — strip scripts, styles, and limit to ~100k chars
        var cleaned = System.Text.RegularExpressions.Regex.Replace(
            html, @"<script[^>]*>[\s\S]*?</script>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        cleaned = System.Text.RegularExpressions.Regex.Replace(
            cleaned, @"<style[^>]*>[\s\S]*?</style>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        cleaned = System.Text.RegularExpressions.Regex.Replace(
            cleaned, @"<!--[\s\S]*?-->", "");

        return cleaned.Length > 100_000 ? cleaned[..100_000] : cleaned;
    }

    private static string StripMarkdownFences(string text)
    {
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = text.IndexOf('\n');
            if (firstNewline >= 0)
            {
                text = text[(firstNewline + 1)..];
            }
        }

        if (text.EndsWith("```", StringComparison.Ordinal))
        {
            text = text[..^3];
        }

        return text.Trim();
    }

    private Result<RawPropertyData> ParseGeminiResponse(
        string jsonText,
        string sourceUrl,
        PropertySource source,
        string rawHtml,
        RawPropertyData? partialResult)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;

            // Check if it's actually a property listing
            if (root.TryGetProperty("isPropertyListing", out var isProp) && !isProp.GetBoolean())
            {
                _logger.LogInformation("Gemini: page is not a property listing: {Url}", sourceUrl);
                return Result<RawPropertyData>.Failure("Page is not a property listing.");
            }

            var attributes = new List<ScrapedAttribute>();

            // Merge partial result attributes first
            if (partialResult is not null)
            {
                attributes.AddRange(partialResult.Attributes);
            }

            var title = GetStringOrDefault(root, "title", partialResult?.Title ?? "Unknown");
            var postalCode = GetStringOrDefault(root, "postalCode", partialResult?.PostalCode ?? "00000");
            var city = GetStringOrDefault(root, "city", partialResult?.City ?? "Unknown");
            var propertyType = ParsePropertyType(
                GetStringOrDefault(root, "propertyType", null),
                partialResult?.PropertyType ?? PropertyType.Etw);

            // Extract well-known numeric attributes
            AddDecimalAttribute(root, "purchasePrice", attributes);
            AddDecimalAttribute(root, "livingArea", attributes);
            AddDecimalAttribute(root, "rooms", attributes);

            // Extract additional attributes
            if (root.TryGetProperty("additionalAttributes", out var additionalAttrs)
                && additionalAttrs.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in additionalAttrs.EnumerateObject())
                {
                    // Skip if already present from exact parser
                    if (attributes.Any(a => string.Equals(a.Key, prop.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    attributes.Add(new ScrapedAttribute(
                        Key: prop.Name,
                        Value: prop.Value.ToString(),
                        DataType: InferDataType(prop.Value),
                        Source: AttributeSource.Enriched));
                }
            }

            // Extract image URLs
            var imageUrls = new List<string>();
            if (root.TryGetProperty("imageUrls", out var imgs) && imgs.ValueKind == JsonValueKind.Array)
            {
                foreach (var img in imgs.EnumerateArray())
                {
                    var url = img.GetString();
                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        imageUrls.Add(url);
                    }
                }
            }

            // If partial had images and LLM didn't find better ones, keep them
            if (imageUrls.Count == 0 && partialResult is not null)
            {
                imageUrls.AddRange(partialResult.ImageUrls);
            }

            var parsingMethod = partialResult is not null
                ? ParsingMethod.LlmFallback
                : ParsingMethod.LlmFull;

            var result = new RawPropertyData(
                PortalId: partialResult?.PortalId ?? ExtractPortalId(sourceUrl),
                Title: title,
                PostalCode: postalCode,
                City: city,
                PropertyType: propertyType,
                SourceUrl: sourceUrl,
                Attributes: attributes.AsReadOnly(),
                ImageUrls: imageUrls.AsReadOnly(),
                ParsingMethod: parsingMethod,
                RawHtml: rawHtml);

            _logger.LogInformation(
                "Gemini parsed {AttrCount} attributes ({Method}) from {Url}",
                attributes.Count,
                parsingMethod,
                sourceUrl);

            return Result<RawPropertyData>.Success(result);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse Gemini JSON response for {Url}", sourceUrl);
            return Result<RawPropertyData>.Failure($"Invalid Gemini response JSON: {ex.Message}");
        }
    }

    private static string GetStringOrDefault(
        JsonElement root, string propertyName, string? fallback)
    {
        if (root.TryGetProperty(propertyName, out var prop)
            && prop.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(prop.GetString()))
        {
            return prop.GetString()!;
        }

        return fallback ?? "Unknown";
    }

    private static void AddDecimalAttribute(
        JsonElement root,
        string propertyName,
        List<ScrapedAttribute> attributes)
    {
        // Skip if already present (from exact parser)
        if (attributes.Any(a => string.Equals(a.Key, propertyName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (root.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            attributes.Add(new ScrapedAttribute(
                Key: propertyName,
                Value: prop.GetDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture),
                DataType: AttributeDataType.Decimal,
                Source: AttributeSource.Enriched));
        }
    }

    private static PropertyType ParsePropertyType(string? value, PropertyType fallback)
    {
        return value?.ToLowerInvariant() switch
        {
            "etw" => PropertyType.Etw,
            "efh" => PropertyType.Efh,
            "mfh" => PropertyType.Mfh,
            "grundstueck" or "grundstück" => PropertyType.Grundstueck,
            _ => fallback
        };
    }

    private static AttributeDataType InferDataType(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Number => AttributeDataType.Decimal,
            JsonValueKind.True or JsonValueKind.False => AttributeDataType.Boolean,
            _ => AttributeDataType.String
        };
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
