namespace PIQ.Client.Shared;

/// <summary>
/// The credentials the client holds for this browser: the platform's application token and the bearer token, supplied
/// at sign-in and <b>kept across page loads</b> until the session expires or the analyst signs out (<c>WAVE-3.8</c>,
/// <c>DEC-128</c>).
/// <para>
/// The WASM bundle is public, so nothing here may be compiled into it. The values live in the browser's
/// <c>localStorage</c> as one session record (<see cref="PiqStoredSession"/>) written by the client's persistence
/// layer, never in the bundle and never in a committed file (<c>DEC-062</c>). A production deployment replaces this
/// with the Entra ID flow (<c>DEC-017</c>, <c>WI-0097</c>).
/// </para>
/// </summary>
public sealed class PiqCredentials
{
    /// <summary>Raised whenever the credentials change, so the shell can re-render without polling.</summary>
    public event Action? Changed;

    /// <summary>Application token the platform gateway requires on every request, when one was supplied.</summary>
    public string? ApplicationToken { get; private set; }

    /// <summary>Bearer token issued by the platform for this session.</summary>
    public string? AccessToken { get; private set; }

    /// <summary>Name of the signed-in principal, as the platform reported it.</summary>
    public string? DisplayName { get; private set; }

    /// <summary>Capabilities the platform granted this session.</summary>
    public IReadOnlyList<string> Capabilities { get; private set; } = Array.Empty<string>();

    /// <summary>Instant the bearer token stops being accepted, when the platform reported one.</summary>
    public DateTimeOffset? ExpiresOnUtc { get; private set; }

    /// <summary>Whether the bearer token has passed its expiry.</summary>
    public bool IsExpired => ExpiresOnUtc is { } expires && expires <= DateTimeOffset.UtcNow;

    /// <summary>Whether a bearer token is held and has not expired.</summary>
    public bool IsSignedIn => !string.IsNullOrWhiteSpace(AccessToken) && !IsExpired;

    /// <summary>Records the credentials a successful sign-in produced.</summary>
    /// <param name="applicationToken">Application token supplied at sign-in.</param>
    /// <param name="accessToken">Bearer token the platform issued.</param>
    /// <param name="displayName">Principal name the platform reported.</param>
    /// <param name="capabilities">Capabilities the platform granted.</param>
    /// <param name="expiresOnUtc">Instant the bearer token stops being accepted, when known.</param>
    public void Remember(
        string applicationToken,
        string accessToken,
        string? displayName,
        IReadOnlyList<string> capabilities,
        DateTimeOffset? expiresOnUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        ApplicationToken = applicationToken;
        AccessToken = accessToken;
        DisplayName = displayName;
        Capabilities = capabilities ?? Array.Empty<string>();
        ExpiresOnUtc = expiresOnUtc;

        Changed?.Invoke();
    }

    /// <summary>Drops every credential. Signing out and an expired session both end here.</summary>
    public void Forget()
    {
        ApplicationToken = null;
        AccessToken = null;
        DisplayName = null;
        Capabilities = Array.Empty<string>();
        ExpiresOnUtc = null;

        Changed?.Invoke();
    }

    /// <summary>Whether the session holds a capability the platform named.</summary>
    /// <param name="capability">Capability identifier, for example <c>Opportunity.Read</c>.</param>
    /// <returns><c>true</c> when the platform granted it.</returns>
    public bool Can(string capability) =>
        !string.IsNullOrWhiteSpace(capability) &&
        Capabilities.Contains(capability, StringComparer.Ordinal);
}
