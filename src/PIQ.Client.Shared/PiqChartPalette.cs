namespace PIQ.Client.Shared;

/// <summary>
/// The colours the two Blazor-rendered chart libraries draw with, read from the stylesheet's own tokens
/// (<c>WAVE-3.11</c>, <c>WI-0170</c>).
/// <para>
/// ApexCharts and Plotly are configured from C#, which cannot read a CSS variable at render time without a browser
/// round trip per chart. The palette therefore travels from <c>js/piq-chart-theme.js</c> — which reads the same
/// <c>--piq-chart-*</c> and surface tokens the price chart reads — and this type is what arrives. It carries no
/// fallback of its own except <see cref="Light"/>, which is the light palette of <c>DEC-127</c> and exists so a first
/// render (or a browser that refused the module) still draws in the default theme rather than in an empty colour.
/// </para>
/// </summary>
/// <param name="Text">Colour of axis labels and chart text (<c>--piq-chart-text</c>).</param>
/// <param name="Grid">Colour of the grid lines (<c>--piq-chart-grid</c>).</param>
/// <param name="Axis">Colour of the axis lines and ticks (<c>--piq-chart-axis</c>).</param>
/// <param name="Line">Colour of a plotted series (<c>--piq-chart-line</c>).</param>
/// <param name="Surface">Panel background (<c>--piq-surface</c>).</param>
/// <param name="Border">Panel border (<c>--piq-border</c>).</param>
/// <param name="TextStrong">Body text colour, used for a title (<c>--piq-text</c>).</param>
/// <param name="Theme">The theme the values were read under: <c>light</c> or <c>dark</c>.</param>
public sealed record PiqChartPalette(
    string Text,
    string Grid,
    string Axis,
    string Line,
    string Surface,
    string Border,
    string TextStrong,
    string Theme)
{
    /// <summary>Whether the palette was read under the dark theme.</summary>
    public bool IsDark => string.Equals(Theme, "dark", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The light palette of <c>DEC-127</c>, identical to the <c>:root</c> tokens in <c>wwwroot/css/app.css</c>. It is the
    /// fallback for a first render and for a browser that refused the module — never a second palette of its own.
    /// </summary>
    public static PiqChartPalette Light { get; } = new(
        Text: "#5b6773",
        Grid: "rgba(91, 103, 115, 0.16)",
        Axis: "rgba(91, 103, 115, 0.35)",
        Line: "#1f6feb",
        Surface: "#ffffff",
        Border: "#d5dde5",
        TextStrong: "#1b2430",
        Theme: "light");

    /// <summary>
    /// Fills every blank value from <paramref name="fallback"/>. A token the browser could not compute (a stylesheet
    /// that has not loaded, a variable that was removed) must not become an empty colour string that the libraries
    /// silently draw as black or transparent.
    /// </summary>
    /// <param name="read">What the browser reported, possibly with blank values.</param>
    /// <param name="fallback">The palette to fill from.</param>
    /// <returns>A palette with no blank colour.</returns>
    public static PiqChartPalette Coalesce(PiqChartPalette? read, PiqChartPalette fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        if (read is null)
        {
            return fallback;
        }

        return new PiqChartPalette(
            Keep(read.Text, fallback.Text),
            Keep(read.Grid, fallback.Grid),
            Keep(read.Axis, fallback.Axis),
            Keep(read.Line, fallback.Line),
            Keep(read.Surface, fallback.Surface),
            Keep(read.Border, fallback.Border),
            Keep(read.TextStrong, fallback.TextStrong),
            string.IsNullOrWhiteSpace(read.Theme) ? fallback.Theme : read.Theme);
    }

    private static string Keep(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;
}
