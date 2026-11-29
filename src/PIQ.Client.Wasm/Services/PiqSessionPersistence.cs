using PIQ.Client.Shared;

namespace PIQ.Client.Wasm.Services;

/// <summary>
/// Keeps the session across page loads (<c>WAVE-3.8</c>, <c>DEC-128</c>): restores what the browser stored, drops it when
/// the platform refuses it or it has expired, and writes every change back.
/// <para>
/// The decision is the platform's: the stored record carries the expiry the token endpoint reported, and a restored
/// session is validated against <c>/api/security/me</c> before the shell renders as signed in. A server that cannot be
/// reached is not a refusal — the session is kept so a restart does not sign the analyst out — while an HTTP refusal
/// clears it and asks again.
/// </para>
/// </summary>
public static class PiqSessionPersistence
{
    /// <summary>Restores the stored session once, then keeps the store in step with every change.</summary>
    /// <param name="services">The client's root service provider.</param>
    /// <returns>A task that completes when the restore has been decided and the subscription is attached.</returns>
    public static async Task InitializeAsync(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var storage = services.GetRequiredService<PiqSessionStorage>();
        var session = services.GetRequiredService<PiqSessionState>();
        var api = services.GetRequiredService<PiqApiClient>();
        var diagnostics = services.GetRequiredService<PiqDiagnostics>();

        var stored = await storage.ReadAsync().ConfigureAwait(false);

        if (stored is not null && stored.IsUsable(DateTimeOffset.UtcNow))
        {
            session.Credentials.Remember(
                stored.ApplicationToken,
                stored.AccessToken,
                stored.DisplayName,
                stored.Capabilities,
                stored.ExpiresOnUtc);

            if (!await api.IsSessionAcceptedAsync().ConfigureAwait(false))
            {
                session.Credentials.Forget();
                await storage.ClearAsync().ConfigureAwait(false);
                diagnostics.TraceVerbose("Session", "The platform refused the stored session; it was cleared.");
            }
            else
            {
                diagnostics.TraceVerbose("Session", $"Restored the stored session for {stored.DisplayName}.");
            }
        }
        else if (stored is not null)
        {
            // A record that cannot be used is removed rather than left to fail again on the next load.
            await storage.ClearAsync().ConfigureAwait(false);
            diagnostics.TraceVerbose("Session", "The stored session had expired and was cleared.");
        }
        else
        {
            diagnostics.TraceVerbose("Session", "No stored session; the client starts signed out.");
        }

        // Subscribed after the restore, so restoring does not immediately write the record back, and attached even when
        // nothing was restored, so the first sign-in in a fresh browser is remembered.
        session.Credentials.Changed += () => _ = SaveAsync(storage, session.Credentials);
    }

    private static async Task SaveAsync(PiqSessionStorage storage, PiqCredentials credentials)
    {
        if (!credentials.IsSignedIn
            || string.IsNullOrWhiteSpace(credentials.ApplicationToken)
            || string.IsNullOrWhiteSpace(credentials.AccessToken))
        {
            await storage.ClearAsync().ConfigureAwait(false);
            return;
        }

        await storage.WriteAsync(new PiqStoredSession(
                credentials.ApplicationToken,
                credentials.AccessToken,
                credentials.DisplayName,
                credentials.Capabilities,
                credentials.ExpiresOnUtc ?? DateTimeOffset.UtcNow.AddDays(30)))
            .ConfigureAwait(false);
    }
}
