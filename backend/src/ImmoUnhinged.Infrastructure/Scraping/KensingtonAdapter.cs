using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Domain.ValueObjects;
using ImmoUnhinged.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ImmoUnhinged.Infrastructure.Scraping;

/// <summary>
/// Kensington International portal adapter.
/// Pipeline: sitemap discovery → headless rendering → parser chain (exact → LLM fallback).
/// </summary>
/// <remarks>
/// The adapter now discovers property URLs from the portal's sitemap rather than
/// attempting to parse search result pages. Each property page is rendered via
/// headless browser, then parsed through the Chain of Responsibility:
/// <list type="number">
/// <item>Exact HTML parser (fast, may be incomplete)</item>
/// <item>Gemini LLM parser (universal fallback, fills gaps)</item>
/// </list>
/// Raw HTML is stored on every result for future parser optimization.
/// </remarks>
public sealed class KensingtonAdapter : IScrapingAdapter
{
    private readonly ISitemapDiscoveryService _sitemapService;
    private readonly HeadlessBrowserProvider _browserProvider;
    private readonly ExactParsingStrategy _exactParser;
    private readonly GeminiParsingStrategy _llmParser;
    private readonly ILogger<KensingtonAdapter> _logger;
    private readonly ScrapingOptions _scrapingOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="KensingtonAdapter"/> class.
    /// </summary>
    public KensingtonAdapter(
        ISitemapDiscoveryService sitemapService,
        HeadlessBrowserProvider browserProvider,
        ExactParsingStrategy exactParser,
        GeminiParsingStrategy llmParser,
        IOptions<ScrapingOptions> scrapingOptions,
        ILogger<KensingtonAdapter> logger)
    {
        _sitemapService = sitemapService;
        _browserProvider = browserProvider;
        _exactParser = exactParser;
        _llmParser = llmParser;
        _scrapingOptions = scrapingOptions.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public PropertySource Source => PropertySource.Kensington;

    /// <inheritdoc />
    public bool CanHandle(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && uri.Host.Contains("kensington", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RawPropertyData>>> ScrapeAsync(
        string searchUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Step 1: Extract the base URL from the search URL
            var uri = new Uri(searchUrl);
            var baseUrl = $"{uri.Scheme}://{uri.Host}";

            _logger.LogInformation(
                "Starting Kensington pipeline for {BaseUrl}",
                baseUrl);

            // Step 2: Discover property URLs from sitemap
            var discoveryResult = await _sitemapService
                .DiscoverPropertyUrlsAsync(baseUrl, cancellationToken)
                .ConfigureAwait(false);

            if (discoveryResult.IsFailure)
            {
                return Result<IReadOnlyList<RawPropertyData>>.Failure(
                    $"Sitemap discovery failed: {discoveryResult.Error}");
            }

            var propertyUrls = discoveryResult.Value;

            if (propertyUrls.Count == 0)
            {
                _logger.LogWarning("No property URLs found in Kensington sitemap");
                return Result<IReadOnlyList<RawPropertyData>>.Success(
                    Array.Empty<RawPropertyData>());
            }

            _logger.LogInformation(
                "Found {Count} property URLs, processing...",
                propertyUrls.Count);

            // Step 3: Process each property URL through the pipeline
            var results = new List<RawPropertyData>();

            foreach (var propertyUrl in propertyUrls)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await ProcessPropertyPageAsync(
                    propertyUrl, cancellationToken).ConfigureAwait(false);

                if (result is not null)
                {
                    results.Add(result);
                }

                // Rate limiting (Constraint C-2)
                if (_scrapingOptions.RequestDelayMs > 0)
                {
                    await Task.Delay(
                        _scrapingOptions.RequestDelayMs,
                        cancellationToken).ConfigureAwait(false);
                }
            }

            _logger.LogInformation(
                "Kensington pipeline complete: {Parsed}/{Total} pages parsed successfully",
                results.Count,
                propertyUrls.Count);

            return Result<IReadOnlyList<RawPropertyData>>.Success(results.AsReadOnly());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kensington pipeline failed");
            return Result<IReadOnlyList<RawPropertyData>>.Failure(
                $"Kensington pipeline failed: {ex.Message}");
        }
    }

    private async Task<RawPropertyData?> ProcessPropertyPageAsync(
        string propertyUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            // Step A: Render the page via headless browser
            var html = await _browserProvider
                .RenderPageAsync(propertyUrl, cancellationToken)
                .ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(html))
            {
                _logger.LogWarning("Empty HTML for {Url}", propertyUrl);
                return null;
            }

            // Step B: Try exact parser first (fast path)
            var exactResult = await _exactParser
                .ParseAsync(html, propertyUrl, PropertySource.Kensington, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (exactResult.IsSuccess && ExactParsingStrategy.IsComplete(exactResult.Value))
            {
                _logger.LogDebug("Exact parser complete for {Url}", propertyUrl);
                // Store raw HTML for future optimization
                return exactResult.Value with { RawHtml = html };
            }

            // Step C: Forward to LLM — with partial result if exact parser got something
            var partialResult = exactResult.IsSuccess ? exactResult.Value : null;

            _logger.LogInformation(
                "Forwarding to LLM ({Reason}) for {Url}",
                partialResult is not null ? "exact parser incomplete" : "no exact result",
                propertyUrl);

            var llmResult = await _llmParser
                .ParseAsync(html, propertyUrl, PropertySource.Kensington, partialResult, cancellationToken)
                .ConfigureAwait(false);

            if (llmResult.IsSuccess)
            {
                return llmResult.Value;
            }

            // Both parsers failed — log and skip this URL
            _logger.LogWarning(
                "Both parsers failed for {Url}: {Error}",
                propertyUrl,
                llmResult.Error);

            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to process property page: {Url}", propertyUrl);
            return null;
        }
    }
}
