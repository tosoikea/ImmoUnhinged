namespace ImmoUnhinged.Domain.Enums;

/// <summary>
/// Indicates the origin of a property attribute value.
/// </summary>
public enum AttributeSource
{
    /// <summary>Value was extracted by web scraping.</summary>
    Scraped,

    /// <summary>Value was estimated by the system (AI or heuristic).</summary>
    Estimated,

    /// <summary>Value was manually entered by the user.</summary>
    UserInput,

    /// <summary>Value was added during AI-powered enrichment.</summary>
    Enriched
}
