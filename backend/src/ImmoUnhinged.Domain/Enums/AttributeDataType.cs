namespace ImmoUnhinged.Domain.Enums;

/// <summary>
/// Specifies the data type of an EAV property attribute value.
/// </summary>
public enum AttributeDataType
{
    /// <summary>Free-text string value.</summary>
    String,

    /// <summary>Decimal number (monetary, area, etc.).</summary>
    Decimal,

    /// <summary>Integer number.</summary>
    Integer,

    /// <summary>Boolean flag.</summary>
    Boolean,

    /// <summary>Date value.</summary>
    Date,

    /// <summary>Enumerated value.</summary>
    Enum
}
