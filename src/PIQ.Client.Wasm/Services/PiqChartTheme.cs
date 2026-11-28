using Microsoft.JSInterop;
using PIQ.Client.Shared;

namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Keeps the palette the two Blazor-rendered chart libraries draw with, and tells them when it changed
/// (<c>WAVE-3.11</c>, <c>WI-0170</c>).
/// <para>
/// One module, one subscription per page: the service starts the JavaScript seam once, holds the palette the stylesheet
/// currently defines, and raises <see cref="Changed"/> when the document's theme changes. A chart component subscribes,
/// rebuilds its library options from <see cref="Palette"/>, and repaints — so a panel that is already drawn follows the
/// toggle instead of keeping the palette it was born with.
/// </para>
/// </summary>
public sealed class PiqChartTheme : IAsyncDisposable
{
    private const string ModulePath = "./js/piq-chart-theme.js";

    private readonly IJSRuntime _javascript;
    private IJSObjectReference? _module;
    private DotNetObjectReference<PiqChartTheme>? _reference;
    private bool _started;

    /// <summary>Creates the service over the browser's JavaScript runtime.</summary>
    /// <param name="javascript">Runtime that reaches the palette module.</param>
    public PiqChartTheme(IJSRuntime javascript)
    {
        ArgumentNullException.ThrowIfNull(javascript);
        _javascript = javascript;
    }

    /// <summary>
    /// The palette in force. Before the browser has answered it is <see cref="PiqChartPalette.Light"/>, which is the
    /// default theme (<c>DEC-127</c>), so a chart never draws with an empty colour.
    /// </summary>
    public PiqChartPalette Palette { get; private set; } = PiqChartPalette.Light;

    /// <summary>Raised after a theme change, once the palette holds the new values.</summary>
    public event Action? Changed;

    /// <summary>
    /// Reads the palette and subscribes to the theme event. Called by every chart component; the work happens once.
    /// A browser that refuses the module leaves <see cref="Palette"/> at its light default and no subscription — the
    /// chart is then correct in the default theme and does not repaint, which is a smaller failure than not drawing.
    /// </summary>
    /// <returns>A task that completes when the palette has been read.</returns>
    public async Task StartAsync()
    {
        if (_started)
        {
            return;
        }

        _started = true;

        try
        {
            _module = await _javascript.InvokeAsync<IJSObjectReference>("import", ModulePath).ConfigureAwait(false);
            _reference = DotNetObjectReference.Create(this);
            var read = await _module.InvokeAsync<PiqChartPalette>("start", _reference).ConfigureAwait(false);
            Palette = PiqChartPalette.Coalesce(read, PiqChartPalette.Light);
        }
        catch (JSException)
        {
            // No module means no subscription: the default palette stands and the chart still draws correctly in light.
        }
        catch (JSDisconnectedException)
        {
        }
        catch (NotSupportedException)
        {
        }
    }

    /// <summary>Re-reads the palette after the document's theme attribute changed and repaints every subscriber.</summary>
    /// <returns>A task that completes when the palette is current.</returns>
    [JSInvokable]
    public async Task OnThemeChanged()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            var read = await _module.InvokeAsync<PiqChartPalette>("read").ConfigureAwait(false);
            Palette = PiqChartPalette.Coalesce(read, Palette);
            Changed?.Invoke();
        }
        catch (JSException)
        {
            // A refused read leaves the previous palette in force; the panel keeps the colours it already drew with.
        }
        catch (JSDisconnectedException)
        {
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("stop").ConfigureAwait(false);
                await _module.DisposeAsync().ConfigureAwait(false);
            }
        }
        catch (JSException)
        {
        }
        catch (JSDisconnectedException)
        {
        }

        _reference?.Dispose();
    }
}
