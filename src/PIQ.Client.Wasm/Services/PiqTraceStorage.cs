using Microsoft.JSInterop;
using PIQ.Client.Shared;

namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Reads and writes the one trace-level preference the client keeps between page loads (<c>WAVE-3.20</c>,
/// <c>DEC-145</c>).
/// <para>
/// The browser's <c>localStorage</c> is behind one module and one key (<c>piq-trace</c>), and every failure — a refused
/// storage, a value this client did not write — is treated as <see cref="PiqTraceLevel.Failures"/>. The level is a
/// display preference, not a credential, and a broken preference must never stop the application from loading.
/// </para>
/// </summary>
public sealed class PiqTraceStorage
{
    /// <summary>The key this client owns for the trace level.</summary>
    public const string StorageKey = "piq-trace";

    private const string ModulePath = "./js/piq-trace.js";

    private readonly IJSRuntime _javascript;
    private IJSObjectReference? _module;

    /// <summary>Creates the storage over the browser's JavaScript runtime.</summary>
    /// <param name="javascript">Runtime that reaches the storage module.</param>
    public PiqTraceStorage(IJSRuntime javascript)
    {
        ArgumentNullException.ThrowIfNull(javascript);
        _javascript = javascript;
    }

    /// <summary>Reads the stored level, or the quiet default when there is none that can be read.</summary>
    /// <returns>The level in force; <see cref="PiqTraceLevel.Failures"/> when nothing usable is stored.</returns>
    public async Task<PiqTraceLevel> ReadAsync()
    {
        try
        {
            var module = await ModuleAsync().ConfigureAwait(false);
            var stored = await module.InvokeAsync<string?>("get").ConfigureAwait(false);

            return PiqTraceLevels.Parse(stored);
        }
        catch (JSException)
        {
            return PiqTraceLevel.Failures;
        }
        catch (JSDisconnectedException)
        {
            return PiqTraceLevel.Failures;
        }
        catch (NotSupportedException)
        {
            return PiqTraceLevel.Failures;
        }
    }

    /// <summary>
    /// Writes the level and reports whether the browser kept it. The level applies to this page regardless; a refused
    /// storage costs the reader only the reload.
    /// </summary>
    /// <param name="level">Level to remember.</param>
    /// <returns><c>true</c> when the stored value is the level that was asked for.</returns>
    public async Task<bool> WriteAsync(PiqTraceLevel level)
    {
        try
        {
            var module = await ModuleAsync().ConfigureAwait(false);
            var stored = await module.InvokeAsync<string?>("set", PiqTraceLevels.ToStorageValue(level)).ConfigureAwait(false);

            return PiqTraceLevels.Parse(stored) == level;
        }
        catch (JSException)
        {
            return false;
        }
        catch (JSDisconnectedException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await _javascript.InvokeAsync<IJSObjectReference>("import", ModulePath).ConfigureAwait(false);
}
