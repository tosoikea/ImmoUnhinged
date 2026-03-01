namespace ImmoUnhinged.Domain.Enums;

/// <summary>
/// Identifies the portal or method from which a property was sourced.
/// </summary>
public enum PropertySource
{
    /// <summary>ImmoScout24 portal.</summary>
    ImmoScout,

    /// <summary>Kensington International portal.</summary>
    Kensington,

    /// <summary>Immowelt portal.</summary>
    Immowelt,

    /// <summary>eBay Kleinanzeigen marketplace.</summary>
    Kleinanzeigen,

    /// <summary>Manually entered by the user.</summary>
    Manual
}
