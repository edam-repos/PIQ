using System.Text.Json;
using Microsoft.JSInterop;
using PIQ.Client.Shared;

namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Reads and writes the one session record the client keeps between page loads (<c>WAVE-3.8</c>, <c>DEC-128</c>).
/// <para>
/// The browser's <c>localStorage</c> is behind one module and one key, and every failure — a refused storage, a record
/// written by an older shape, invalid JSON — is treated as "no session" rather than an exception at startup. A broken
/// record must never stop the application from loading; it must only cost the analyst a sign-in.
/// </para>
/// </summary>
public sealed class PiqSessionStorage
{
    /// <summary>The single key this client owns in browser storage.</summary>
    public const string StorageKey = "piq-session";

    private const string ModulePath = "./js/piq-session.js";

    private readonly IJSRuntime _javascript;
    private IJSObjectReference? _module;

    /// <summary>Creates the storage over the browser's JavaScript runtime.</summary>
    /// <param name="javascript">Runtime that reaches the storage module.</param>
    public PiqSessionStorage(IJSRuntime javascript)
    {
        ArgumentNullException.ThrowIfNull(javascript);
        _javascript = javascript;
    }

    /// <summary>Reads the stored session, or <c>null</c> when there is none that can be read.</summary>
    /// <returns>The record, or <c>null</c>.</returns>
    public async Task<PiqStoredSession?> ReadAsync()
    {
        try
        {
            var module = await ModuleAsync().ConfigureAwait(false);
            var json = await module.InvokeAsync<string?>("read", StorageKey).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<PiqStoredSession>(json, PiqClientJson.Options);
        }
        catch (JSException)
        {
            return null;
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
        catch (JsonException)
        {
            // A record this client cannot read is not a session; the caller clears it.
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Writes the session record. A refused storage leaves the session working for this page.</summary>
    /// <param name="session">Record to store.</param>
    public async Task WriteAsync(PiqStoredSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        try
        {
            var module = await ModuleAsync().ConfigureAwait(false);
            var json = JsonSerializer.Serialize(session, PiqClientJson.Options);
            await module.InvokeVoidAsync("write", StorageKey, json).ConfigureAwait(false);
        }
        catch (JSException)
        {
            // Not remembered, but the session still works; nothing is reported as a failure.
        }
        catch (JSDisconnectedException)
        {
        }
    }

    /// <summary>Removes the stored session, on sign-out, on expiry and when the record cannot be used.</summary>
    public async Task ClearAsync()
    {
        try
        {
            var module = await ModuleAsync().ConfigureAwait(false);
            await module.InvokeVoidAsync("remove", StorageKey).ConfigureAwait(false);
        }
        catch (JSException)
        {
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await _javascript.InvokeAsync<IJSObjectReference>("import", ModulePath).ConfigureAwait(false);
}
