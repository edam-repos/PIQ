namespace PIQ.Client.Shared;

/// <summary>
/// One data source as the client reads it (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): who it is, what it serves and whether
/// the host holds the configuration it needs. A source that is not configured is the reason a kind of fact is missing.
/// </summary>
/// <param name="ProviderId">Provider identifier, for example <c>sec-edgar</c>.</param>
/// <param name="DisplayName">Name a reader recognises.</param>
/// <param name="Categories">Data categories the provider serves, as names.</param>
/// <param name="IsConfigured">Whether the host holds the configuration the provider needs.</param>
/// <param name="Feed">Provenance feed identifier the provider records.</param>
public sealed record PiqDataSource(
    string ProviderId,
    string DisplayName,
    IReadOnlyList<string> Categories,
    bool IsConfigured,
    string Feed);
