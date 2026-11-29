using PIQ.Client.Shared;

namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Applies the browser's stored trace level once, before the first diagnostic is recorded (<c>WAVE-3.20</c>,
/// <c>DEC-145</c>).
/// <para>
/// It runs before the session restore on purpose: a restored session's lifecycle line must be admitted at the level the
/// reader chose, not at the default it would have had a moment earlier. Nothing is traced here — applying a preference
/// is not a workflow fact.
/// </para>
/// </summary>
public static class PiqTracePreference
{
    /// <summary>Reads <c>piq-trace</c> and applies it to the one diagnostics sink.</summary>
    /// <param name="services">The client's root service provider.</param>
    /// <returns>A task that completes when the level is in force.</returns>
    public static async Task InitializeAsync(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var storage = services.GetRequiredService<PiqTraceStorage>();
        var diagnostics = services.GetRequiredService<PiqDiagnostics>();

        diagnostics.SetTraceLevel(await storage.ReadAsync().ConfigureAwait(false));
    }
}
