using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Column sizing conventions used by the relational system of record. Values are applied by
/// configuration classes so every table is explicit about precision, scale and length.
/// </summary>
internal static class PersistenceConventions
{
    /// <summary>Precision for monetary and price amounts.</summary>
    public const int MoneyPrecision = 18;

    /// <summary>Scale for monetary and price amounts.</summary>
    public const int MoneyScale = 4;

    /// <summary>Precision for ratio and sensitivity values.</summary>
    public const int RatioPrecision = 18;

    /// <summary>Scale for ratio and sensitivity values.</summary>
    public const int RatioScale = 6;

    /// <summary>Default string length for names, labels and classifications.</summary>
    public const int DefaultStringLength = 256;

    /// <summary>Length for short codes (symbols, currencies, tickers).</summary>
    public const int ShortCodeLength = 32;

    /// <summary>Length for classification labels (sector, industry, event type).</summary>
    public const int ClassificationLength = 128;

    /// <summary>Long-form content column type.</summary>
    public const string LongTextColumnType = "nvarchar(max)";

    /// <summary>
    /// Applies <see cref="MoneyPrecision"/>/<see cref="MoneyScale"/> to every decimal property that does
    /// not already declare a precision, so no decimal column is configured by accident.
    /// </summary>
    /// <param name="entityType">Entity or owned type under configuration.</param>
    public static void ApplyDefaultDecimalPrecision(this IMutableEntityType entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        foreach (var property in entityType.GetProperties())
        {
            if (property.ClrType == typeof(decimal) && property.GetPrecision() is null)
            {
                property.SetPrecision(MoneyPrecision);
                property.SetScale(MoneyScale);
            }
        }
    }

    /// <summary>
    /// Applies <see cref="DefaultStringLength"/> to every string property that does not already declare a
    /// length or column type.
    /// </summary>
    /// <param name="entityType">Entity or owned type under configuration.</param>
    public static void ApplyDefaultStringLength(this IMutableEntityType entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        foreach (var property in entityType.GetProperties())
        {
            if (property.ClrType == typeof(string) &&
                property.GetMaxLength() is null &&
                property.GetColumnType() is null)
            {
                property.SetMaxLength(DefaultStringLength);
            }
        }
    }
}
