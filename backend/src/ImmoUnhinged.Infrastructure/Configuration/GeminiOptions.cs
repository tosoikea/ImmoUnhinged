namespace ImmoUnhinged.Infrastructure.Configuration;

/// <summary>
/// Strongly-typed configuration for Google Gemini API integration.
/// Bound via <c>IOptions&lt;GeminiOptions&gt;</c> from the "Gemini" config section.
/// </summary>
public sealed class GeminiOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Gemini";

    /// <summary>Gets or sets the Gemini API key.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the model to use. Default: gemini-2.5-flash.</summary>
    public string Model { get; set; } = "gemini-2.5-flash";

    /// <summary>Gets or sets the temperature for generation (0.0 = deterministic, 1.0 = creative).</summary>
    public float Temperature { get; set; } = 0.1f;

    /// <summary>Gets or sets the maximum output tokens.</summary>
    public int MaxOutputTokens { get; set; } = 8192;
}
