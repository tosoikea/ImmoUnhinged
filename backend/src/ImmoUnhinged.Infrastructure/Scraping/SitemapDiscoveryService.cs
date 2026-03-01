using System.Xml.Linq;
using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ImmoUnhinged.Infrastructure.Scraping;

/// <summary>
/// Discovers property listing URLs from a portal's sitemap chain.
/// Flow: robots.txt → sitemap index → property sub-sitemaps → individual URLs.
/// </summary>
/// <remarks>
/// robots.txt is typically not JS-gated, but sitemap XML may be.
/// Falls back to <see cref="HeadlessBrowserProvider"/> when HTTP returns 403.
/// </remarks>
public sealed class SitemapDiscoveryService : ISitemapDiscoveryService
{
    private readonly HttpClient _httpClient;
    private readonly HeadlessBrowserProvider _browserProvider;
    private readonly ILogger<SitemapDiscoveryService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SitemapDiscoveryService"/> class.
    /// </summary>
    public SitemapDiscoveryService(
        HttpClient httpClient,
        HeadlessBrowserProvider browserProvider,
        ILogger<SitemapDiscoveryService> logger)
    {
        _httpClient = httpClient;
        _browserProvider = browserProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<string>>> DiscoverPropertyUrlsAsync(
        string portalBaseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var baseUri = new Uri(portalBaseUrl.TrimEnd('/'));

            // Step 1: Fetch robots.txt to find sitemap URLs
            var sitemapUrls = await DiscoverSitemapUrlsFromRobotsTxtAsync(
                baseUri, cancellationToken).ConfigureAwait(false);

            if (sitemapUrls.Count == 0)
            {
                // Fallback: try common sitemap locations
                sitemapUrls = new List<string>
                {
                    $"{baseUri}/sitemap.xml",
                    $"{baseUri}/?type=1533906435" // TYPO3 sitemap pattern
                };
            }

            _logger.LogInformation(
                "Found {Count} sitemap URL(s) for {Portal}",
                sitemapUrls.Count,
                baseUri.Host);

            // Step 2: Parse all sitemaps and collect property URLs
            var allPropertyUrls = new List<string>();

            foreach (var sitemapUrl in sitemapUrls)
            {
                var urls = await ParseSitemapAsync(
                    sitemapUrl, baseUri, cancellationToken).ConfigureAwait(false);
                allPropertyUrls.AddRange(urls);
            }

            // Deduplicate
            var uniqueUrls = allPropertyUrls.Distinct().ToList();

            _logger.LogInformation(
                "Discovered {Count} unique property URLs from {Portal}",
                uniqueUrls.Count,
                baseUri.Host);

            return Result<IReadOnlyList<string>>.Success(uniqueUrls.AsReadOnly());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Sitemap discovery failed for {Portal}", portalBaseUrl);
            return Result<IReadOnlyList<string>>.Failure(
                $"Sitemap discovery failed: {ex.Message}");
        }
    }

    private async Task<List<string>> DiscoverSitemapUrlsFromRobotsTxtAsync(
        Uri baseUri,
        CancellationToken cancellationToken)
    {
        var sitemapUrls = new List<string>();
        var robotsTxtUrl = $"{baseUri}/robots.txt";

        try
        {
            var response = await _httpClient
                .GetAsync(robotsTxtUrl, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("robots.txt returned {StatusCode}", (int)response.StatusCode);
                return sitemapUrls;
            }

            var content = await response.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            // Parse "Sitemap:" directives
            foreach (var line in content.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("Sitemap:", StringComparison.OrdinalIgnoreCase))
                {
                    var url = trimmed["Sitemap:".Length..].Trim();
                    if (Uri.TryCreate(url, UriKind.Absolute, out _))
                    {
                        sitemapUrls.Add(url);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch robots.txt from {Url}", robotsTxtUrl);
        }

        return sitemapUrls;
    }

    private async Task<List<string>> ParseSitemapAsync(
        string sitemapUrl,
        Uri baseUri,
        CancellationToken cancellationToken)
    {
        var propertyUrls = new List<string>();

        try
        {
            var content = await FetchContentAsync(sitemapUrl, cancellationToken)
                .ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(content))
            {
                return propertyUrls;
            }

            // Try XML parsing first (works with direct HTTP responses)
            if (TryParseAsXml(content, baseUri, sitemapUrl, propertyUrls, cancellationToken))
            {
                return propertyUrls;
            }

            // Fallback: extract URLs via regex (handles browser-rendered XML/HTML)
            _logger.LogInformation(
                "XML parsing failed for {Url}, falling back to URL extraction from content",
                sitemapUrl);

            return await ExtractUrlsFromContentAsync(
                content, baseUri, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to parse sitemap at {Url}", sitemapUrl);
        }

        return propertyUrls;
    }

    private bool TryParseAsXml(
        string content,
        Uri baseUri,
        string sitemapUrl,
        List<string> propertyUrls,
        CancellationToken cancellationToken)
    {
        try
        {
            var doc = XDocument.Parse(content);
            var ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

            // Check if this is a sitemap index
            var sitemapElements = doc.Descendants(ns + "sitemap").ToList();

            if (sitemapElements.Count > 0)
            {
                _logger.LogInformation(
                    "Found sitemap index with {Count} sub-sitemaps",
                    sitemapElements.Count);

                foreach (var sitemap in sitemapElements)
                {
                    var loc = sitemap.Element(ns + "loc")?.Value;
                    if (!string.IsNullOrWhiteSpace(loc) && IsPropertySitemap(loc))
                    {
                        var subUrls = ParseSitemapAsync(loc, baseUri, cancellationToken)
                            .GetAwaiter().GetResult();
                        propertyUrls.AddRange(subUrls);
                    }
                }

                return true;
            }

            // URL set
            var urlElements = doc.Descendants(ns + "url").ToList();

            foreach (var urlElement in urlElements)
            {
                var loc = urlElement.Element(ns + "loc")?.Value;
                if (!string.IsNullOrWhiteSpace(loc) && IsPropertyUrl(loc))
                {
                    propertyUrls.Add(loc);
                }
            }

            _logger.LogInformation(
                "Parsed sitemap {Url}: {Total} URLs, {Properties} property URLs",
                sitemapUrl,
                urlElements.Count,
                propertyUrls.Count);

            return true;
        }
        catch (System.Xml.XmlException)
        {
            return false; // Signal caller to use fallback
        }
    }

    private async Task<List<string>> ExtractUrlsFromContentAsync(
        string content,
        Uri baseUri,
        CancellationToken cancellationToken)
    {
        var propertyUrls = new List<string>();

        // Extract all absolute URLs from the content (handles both rendered XML and HTML)
        var urlPattern = new System.Text.RegularExpressions.Regex(
            @"https?://[^\s""'<>]+",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var matches = urlPattern.Matches(content);
        var sitemapSubUrls = new List<string>();

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            var url = match.Value.TrimEnd('/', ')');

            // Check if it's a sub-sitemap to recurse into
            if (IsPropertySitemap(url) && url.Contains("sitemap", StringComparison.OrdinalIgnoreCase))
            {
                sitemapSubUrls.Add(url);
                continue;
            }

            // Check if it's a direct property URL
            if (url.Contains(baseUri.Host, StringComparison.OrdinalIgnoreCase) && IsPropertyUrl(url))
            {
                propertyUrls.Add(url);
            }
        }

        // Recurse into discovered sub-sitemaps
        foreach (var subUrl in sitemapSubUrls.Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation("Recursing into sub-sitemap: {Url}", subUrl);

            var subUrls = await ParseSitemapAsync(subUrl, baseUri, cancellationToken)
                .ConfigureAwait(false);
            propertyUrls.AddRange(subUrls);
        }

        _logger.LogInformation(
            "Extracted {Count} property URLs via fallback regex",
            propertyUrls.Count);

        return propertyUrls;
    }

    private async Task<string> FetchContentAsync(
        string url,
        CancellationToken cancellationToken)
    {
        try
        {
            // Try direct HTTP first (fast)
            var response = await _httpClient
                .GetAsync(url, cancellationToken)
                .ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content
                    .ReadAsStringAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            _logger.LogInformation(
                "Direct HTTP returned {StatusCode} for {Url}, falling back to headless browser",
                (int)response.StatusCode,
                url);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HTTP request failed for {Url}", url);
        }

        // Fallback to headless browser
        return await _browserProvider
            .RenderPageAsync(url, cancellationToken)
            .ConfigureAwait(false);
    }

    private static bool IsPropertySitemap(string url)
    {
        var lower = url.ToLowerInvariant();
        return lower.Contains("property", StringComparison.Ordinal)
            || lower.Contains("immobil", StringComparison.Ordinal)
            || lower.Contains("immo", StringComparison.Ordinal)
            || lower.Contains("objekt", StringComparison.Ordinal)
            || lower.Contains("estate", StringComparison.Ordinal)
            || lower.Contains("listing", StringComparison.Ordinal);
    }

    private static bool IsPropertyUrl(string url)
    {
        var lower = url.ToLowerInvariant();
        return lower.Contains("/immobil", StringComparison.Ordinal)
            || lower.Contains("/property", StringComparison.Ordinal)
            || lower.Contains("/objekt", StringComparison.Ordinal)
            || lower.Contains("/expose", StringComparison.Ordinal)
            || lower.Contains("/angebot", StringComparison.Ordinal)
            || lower.Contains("/kaufen/", StringComparison.Ordinal)
            || lower.Contains("/mieten/", StringComparison.Ordinal)
            || lower.Contains("/haus/", StringComparison.Ordinal)
            || lower.Contains("/wohnung/", StringComparison.Ordinal);
    }
}
