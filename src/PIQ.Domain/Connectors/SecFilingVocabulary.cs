namespace PIQ.Domain.Connectors;

/// <summary>
/// What an SEC form and its items mean in words a reader can use (<c>WAVE-3.49</c>, <c>WI-0230</c>). A filing event that says
/// "8-K (8-K) … Classified Unclassified" is bookkeeping; "Current report — Item 2.02 Results of operations and financial condition"
/// is the event.
/// </summary>
public static class SecFilingVocabulary
{
    private static readonly Dictionary<string, string> Forms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["8-K"] = "Current report (material event)",
        ["10-K"] = "Annual report",
        ["10-Q"] = "Quarterly report",
        ["20-F"] = "Annual report (foreign private issuer)",
        ["6-K"] = "Interim report (foreign private issuer)",
        ["4"] = "Insider transaction",
        ["3"] = "Initial insider holdings",
        ["5"] = "Annual insider holdings",
        ["SC 13D"] = "Stake disclosure (activist)",
        ["SC 13G"] = "Stake disclosure (passive)",
        ["DEF 14A"] = "Annual proxy statement",
        ["S-1"] = "Registration statement",
        ["S-3"] = "Shelf registration statement",
        ["S-8"] = "Employee share registration",
        ["424B4"] = "Prospectus (final)",
        ["8-A12B"] = "Listing registration",
        ["25-NSE"] = "Listing removal",
    };

    private static readonly Dictionary<string, string> Items = new(StringComparer.OrdinalIgnoreCase)
    {
        ["1.01"] = "Entry into a material agreement",
        ["1.02"] = "Termination of a material agreement",
        ["1.03"] = "Bankruptcy or receivership",
        ["2.01"] = "Completion of an acquisition or disposal",
        ["2.02"] = "Results of operations and financial condition",
        ["2.03"] = "Creation of a material obligation",
        ["2.05"] = "Costs of restructuring",
        ["2.06"] = "Material impairment",
        ["3.01"] = "Delisting or listing-standard notice",
        ["3.02"] = "Unregistered sale of equity",
        ["3.03"] = "Material modification of rights",
        ["4.01"] = "Change of certifying accountant",
        ["4.02"] = "Non-reliance on previously issued financials",
        ["5.01"] = "Change in control",
        ["5.02"] = "Departure or appointment of directors or officers",
        ["5.03"] = "Amendment of bylaws or fiscal year",
        ["5.07"] = "Shareholder vote results",
        ["7.01"] = "Regulation FD disclosure",
        ["8.01"] = "Other material event",
        ["9.01"] = "Financial statements and exhibits",
    };

    /// <summary>The readable meaning of a form, or <c>null</c> when the form is not in the vocabulary.</summary>
    /// <param name="form">Form identifier as the SEC writes it, for example <c>8-K</c>.</param>
    /// <returns>The meaning, or <c>null</c>.</returns>
    public static string? FormLabel(string? form) =>
        !string.IsNullOrWhiteSpace(form) && Forms.TryGetValue(form.Trim(), out var label) ? label : null;

    /// <summary>The readable meaning of an 8-K item, or <c>null</c> when it is not in the vocabulary.</summary>
    /// <param name="item">Item number, for example <c>2.02</c>.</param>
    /// <returns>The meaning, or <c>null</c>.</returns>
    public static string? ItemLabel(string? item) =>
        !string.IsNullOrWhiteSpace(item) && Items.TryGetValue(item.Trim(), out var label) ? label : null;

    /// <summary>Whether a form is one of the filing forms the platform records as events.</summary>
    /// <param name="form">Form identifier.</param>
    /// <returns><c>true</c> when the vocabulary knows it.</returns>
    public static bool IsKnownForm(string? form) =>
        !string.IsNullOrWhiteSpace(form) && Forms.ContainsKey(form.Trim());

    /// <summary>Splits the comma-separated item list an SEC filing carries, trimmed and without empties.</summary>
    /// <param name="items">Raw item list, for example <c>"2.02, 9.01"</c>.</param>
    /// <returns>The item numbers.</returns>
    public static IReadOnlyList<string> SplitItems(string? items) =>
        string.IsNullOrWhiteSpace(items)
            ? []
            : items.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
