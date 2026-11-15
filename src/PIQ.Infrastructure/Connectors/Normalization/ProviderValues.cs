using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>
/// Defensive readers for provider payload values. Providers omit fields, send <c>null</c>, send numbers
/// as strings and send markup in text fields; these helpers keep that untidiness inside the normalizer
/// instead of letting it leak into canonical entities.
/// </summary>
internal static partial class ProviderValues
{
    /// <summary>Returns a trimmed string property, or <c>null</c> when absent, empty or not a string.</summary>
    public static string? GetStringOrNull(this JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => null,
        };

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    /// <summary>Returns a numeric property, accepting JSON numbers and numeric strings.</summary>
    public static decimal? GetDecimalOrNull(this JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return ReadDecimal(value);
    }

    /// <summary>Returns a numeric property, or <c>0</c> when it is absent or unusable.</summary>
    public static decimal GetDecimalOrZero(this JsonElement element, string propertyName) =>
        element.GetDecimalOrNull(propertyName) ?? 0m;

    /// <summary>Reads a JSON element as a decimal, accepting numbers and numeric strings.</summary>
    public static decimal? ReadDecimal(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Number when value.TryGetDecimal(out var number):
                return number;
            case JsonValueKind.String:
                var text = value.GetString();
                return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : null;
            default:
                return null;
        }
    }

    /// <summary>Reads a JSON element as a long, accepting numbers and numeric strings.</summary>
    public static long? ReadInt64(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Number when value.TryGetInt64(out var number):
                return number;
            case JsonValueKind.String:
                var text = value.GetString();
                return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : null;
            default:
                return null;
        }
    }

    /// <summary>Converts a UNIX timestamp in seconds to a UTC instant.</summary>
    public static DateTimeOffset? FromUnixSeconds(long? seconds) =>
        seconds is { } value && value > 0
            ? DateTimeOffset.FromUnixTimeSeconds(value)
            : null;

    /// <summary>Converts a provider date string to a date, or <c>null</c> when it is not one.</summary>
    public static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    /// <summary>Removes markup and collapses whitespace from a feed or provider text field.</summary>
    public static string StripMarkup(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var withoutTags = HtmlTagPattern().Replace(text, " ");
        var decoded = System.Net.WebUtility.HtmlDecode(withoutTags);

        return WhitespacePattern().Replace(decoded, " ").Trim();
    }

    /// <summary>
    /// Truncates a value to the relational column length. Canonical columns are sized; a provider field
    /// longer than the column must be cut by us, not by a database exception at write time.
    /// </summary>
    public static string Truncate(string? text, int maximumLength)
    {
        const int DefaultStringLength = 256;

        var value = text ?? string.Empty;
        var limit = maximumLength > 0 ? maximumLength : DefaultStringLength;

        return value.Length <= limit ? value : value[..limit];
    }

    [GeneratedRegex("<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagPattern();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespacePattern();
}
