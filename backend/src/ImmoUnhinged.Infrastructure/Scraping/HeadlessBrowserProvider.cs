using ImmoUnhinged.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace ImmoUnhinged.Infrastructure.Scraping;

/// <summary>
/// Provides headless browser page rendering via Playwright Chromium.
/// Used as a fallback when direct HTTP requests are blocked (403, Cloudflare, JS-rendered pages).
/// </summary>
/// <remarks>
/// This provider manages the Playwright lifecycle: browser launch, page navigation,
/// JavaScript rendering wait, and cleanup. It is designed as a shared service
/// (registered as singleton) to reuse the browser instance across scraping operations.
/// </remarks>
public sealed class HeadlessBrowserProvider : IAsyncDisposable
{
    private readonly ILogger<HeadlessBrowserProvider> _logger;
    private readonly ScrapingOptions _options;
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="HeadlessBrowserProvider"/> class.
    /// </summary>
    /// <param name="options">Scraping configuration options.</param>
    /// <param name="logger">Logger instance.</param>
    public HeadlessBrowserProvider(
        IOptions<ScrapingOptions> options,
        ILogger<HeadlessBrowserProvider> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Renders a page at the given URL using a headless Chromium browser,
    /// waits for JavaScript to complete, and returns the fully-rendered HTML.
    /// </summary>
    /// <param name="url">The URL to render.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The fully-rendered page HTML after JavaScript execution.</returns>
    public async Task<string> RenderPageAsync(string url, CancellationToken cancellationToken = default)
    {
        var browser = await EnsureBrowserAsync().ConfigureAwait(false);

        _logger.LogInformation("Rendering page via headless browser: {Url}", url);

        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = _options.UserAgent,
            Locale = "de-DE",
            TimezoneId = "Europe/Berlin",
            ViewportSize = new ViewportSize { Width = 1920, Height = 1080 }
        }).ConfigureAwait(false);

        try
        {
            var page = await context.NewPageAsync().ConfigureAwait(false);

            try
            {
                // Navigate and wait for DOM to be ready.
                // Avoid NetworkIdle — it hangs on sites with analytics/websockets.
                await page.GotoAsync(url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = _options.TimeoutSeconds * 1000
                }).ConfigureAwait(false);

                // Extra wait for any late-loading dynamic content
                await page.WaitForTimeoutAsync(2000).ConfigureAwait(false);

                var html = await page.ContentAsync().ConfigureAwait(false);

                _logger.LogInformation(
                    "Headless render complete: {Length} characters of HTML",
                    html.Length);

                return html;
            }
            finally
            {
                await page.CloseAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            await context.CloseAsync().ConfigureAwait(false);
        }
    }

    private async Task<IBrowser> EnsureBrowserAsync()
    {
        if (_browser is { IsConnected: true })
        {
            return _browser;
        }

        await _initLock.WaitAsync().ConfigureAwait(false);

        try
        {
            if (_browser is { IsConnected: true })
            {
                return _browser;
            }

            _logger.LogInformation("Launching headless Chromium browser...");

            _playwright = await Playwright.CreateAsync().ConfigureAwait(false);

            var launchOptions = new BrowserTypeLaunchOptions
            {
                Headless = true,
                Args = new[]
                {
                    "--disable-blink-features=AutomationControlled",
                    "--no-sandbox",
                    "--disable-dev-shm-usage"
                }
            };

            if (!string.IsNullOrWhiteSpace(_options.ProxyUrl))
            {
                launchOptions.Proxy = new Proxy { Server = _options.ProxyUrl };
            }

            _browser = await _playwright.Chromium.LaunchAsync(launchOptions).ConfigureAwait(false);

            _logger.LogInformation("Headless Chromium browser launched successfully");

            return _browser;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync().ConfigureAwait(false);
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        _initLock.Dispose();
    }
}
