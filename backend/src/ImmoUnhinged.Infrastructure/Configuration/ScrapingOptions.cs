namespace ImmoUnhinged.Infrastructure.Configuration;

/// <summary>
/// Strongly-typed configuration for web scraping behaviour.
/// Bound via <c>IOptions&lt;ScrapingOptions&gt;</c> from the "Scraping" config section.
/// </summary>
public sealed class ScrapingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Scraping";

    /// <summary>Gets or sets the optional proxy URL for routing requests. Null disables proxying.</summary>
    public string? ProxyUrl { get; set; }

    /// <summary>
    /// Gets or sets the delay in milliseconds between consecutive HTTP requests
    /// to the same portal. Default: 3000 ms (per Constraint C-2: max 1 request / 3 seconds).
    /// </summary>
    public int RequestDelayMs { get; set; } = 3000;

    /// <summary>Gets or sets the User-Agent header for scraping requests.</summary>
    public string UserAgent { get; set; } =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    /// <summary>Gets or sets the maximum number of retries on transient failure (429/503).</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Gets or sets the request timeout in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 30;
}
