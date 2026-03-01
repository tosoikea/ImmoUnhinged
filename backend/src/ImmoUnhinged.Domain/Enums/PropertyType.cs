namespace ImmoUnhinged.Domain.Enums;

/// <summary>
/// Classifies the type of real estate property.
/// </summary>
public enum PropertyType
{
    /// <summary>Eigentumswohnung (condominium).</summary>
    Etw,

    /// <summary>Einfamilienhaus (detached house).</summary>
    Efh,

    /// <summary>Mehrfamilienhaus (multi-family house).</summary>
    Mfh,

    /// <summary>Grundstück (plot of land).</summary>
    Grundstueck
}
