using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.ValueObjects;

namespace ImmoUnhinged.Domain.Interfaces;

/// <summary>
/// Chain of Responsibility: parses rendered HTML into structured property data.
/// Each implementation attempts extraction; if its result is incomplete it signals
/// the orchestrator to forward to the next parser in the chain.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>ExactParsingStrategy</c> — fast, brittle HTML selectors for known portals</item>
/// <item><c>GeminiParsingStrategy</c> — LLM fallback/primary for unknown or changed markup</item>
/// </list>
/// </remarks>
public interface IPropertyPageParser
{
    /// <summary>
    /// Attempts to parse property data from rendered HTML.
    /// </summary>
    /// <param name="html">The fully-rendered page HTML.</param>
    /// <param name="sourceUrl">The URL the HTML was fetched from.</param>
    /// <param name="source">The portal source for attribution.</param>
    /// <param name="partialResult">
    /// Optional partial result from a previous parser in the chain.
    /// When provided, this parser should fill in missing fields rather than starting from scratch.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the parsed property data on success,
    /// or an error message on failure.
    /// </returns>
    Task<Result<RawPropertyData>> ParseAsync(
        string html,
        string sourceUrl,
        PropertySource source,
        RawPropertyData? partialResult = null,
        CancellationToken cancellationToken = default);
}
