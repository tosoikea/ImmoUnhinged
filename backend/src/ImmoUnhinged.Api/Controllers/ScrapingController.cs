using ImmoUnhinged.Application.DTOs;
using ImmoUnhinged.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoUnhinged.Api.Controllers;

/// <summary>
/// Handles web scraping operations for property portal search URLs.
/// Thin controller — all business logic is delegated to <see cref="IScrapingService"/>.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public sealed class ScrapingController : ControllerBase
{
    private readonly IScrapingService _scrapingService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScrapingController"/> class.
    /// </summary>
    /// <param name="scrapingService">The scraping orchestration service.</param>
    public ScrapingController(IScrapingService scrapingService)
    {
        _scrapingService = scrapingService;
    }

    /// <summary>
    /// Scrapes property listings from a portal search URL.
    /// The system auto-detects the portal from the URL and uses the appropriate adapter.
    /// </summary>
    /// <param name="request">The search URL to scrape.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Scraped property listings or a ProblemDetails error.</returns>
    /// <response code="200">Successfully scraped properties.</response>
    /// <response code="422">Unprocessable — unknown portal or scraping failure.</response>
    [HttpPost("search")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ScrapeSearchUrlResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ScrapeSearchAsync(
        [FromBody] ScrapeSearchUrlRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _scrapingService.ScrapeAsync(request, cancellationToken);

        return result.Match<IActionResult>(
            onSuccess: response => Ok(response),
            onFailure: error => Problem(
                detail: error,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "Scraping Failed"));
    }
}
