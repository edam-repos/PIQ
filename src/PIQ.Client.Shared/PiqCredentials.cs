namespace PIQ.Client.Shared;

/// <summary>
/// The credentials the client holds for the current tab: the platform's application token and the bearer token, both
/// supplied at sign-in and kept <b>in memory only</b>. The WASM bundle is public, so nothing here may be compiled into
/// it or written to browser storage (<c>DEC-062</c>, WAVE-1.6 constraint 5).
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

    /// <summary>Whether a bearer token is held.</summary>
    public bool IsSignedIn => !string.IsNullOrWhiteSpace(AccessToken);

    /// <summary>Records the credentials a successful sign-in produced.</summary>
    /// <param name="applicationToken">Application token supplied at sign-in.</param>
    /// <param name="accessToken">Bearer token the platform issued.</param>
    /// <param name="displayName">Principal name the platform reported.</param>
    /// <param name="capabilities">Capabilities the platform granted.</param>
    public void Remember(
        string applicationToken,
        string accessToken,
        string? displayName,
        IReadOnlyList<string> capabilities)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        ApplicationToken = applicationToken;
        AccessToken = accessToken;
        DisplayName = displayName;
        Capabilities = capabilities ?? Array.Empty<string>();

        Changed?.Invoke();
    }

    /// <summary>Drops every credential. A browser refresh does the same thing, by design.</summary>
    public void Forget()
    {
        ApplicationToken = null;
        AccessToken = null;
        DisplayName = null;
        Capabilities = Array.Empty<string>();

        Changed?.Invoke();
    }

    /// <summary>Whether the session holds a capability the platform named.</summary>
    /// <param name="capability">Capability identifier, for example <c>Opportunity.Read</c>.</param>
    /// <returns><c>true</c> when the platform granted it.</returns>
    public bool Can(string capability) =>
        !string.IsNullOrWhiteSpace(capability) &&
        Capabilities.Contains(capability, StringComparer.Ordinal);
}
