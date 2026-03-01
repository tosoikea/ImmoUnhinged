namespace ImmoUnhinged.Domain.Enums;

/// <summary>
/// Tracks how property data was extracted from a page.
/// Used for quality tracking and parser optimization.
/// </summary>
public enum ParsingMethod
{
    /// <summary>Data extracted by a portal-specific exact HTML parser.</summary>
    ExactParser,

    /// <summary>Data fully extracted by LLM (no exact parser available).</summary>
    LlmFull,

    /// <summary>Data partially parsed by exact parser, gaps filled by LLM.</summary>
    LlmFallback
}
