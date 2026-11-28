namespace PIQ.Client.Shared;

/// <summary>
/// The session the client keeps between page loads (<c>WAVE-3.8</c>, <c>DEC-128</c>): the two tokens, who they belong
/// to, what the platform granted, and when the bearer token stops being accepted.
/// <para>
/// This replaces the "in memory only" rule for the <b>development</b> identity model (<c>DEC-062</c>): a page refresh
/// used to sign the analyst out, and the lead asked for a session that survives a day's work and expires after a month
/// of inactivity rather than at every reload. The record is a session, not a credential file: it is cleared on sign
/// out, on expiry and whenever a stored value cannot be parsed, and a production deployment must not use it — that is
/// the Entra ID work (<c>WI-0097</c>, <c>DEC-017</c>).
/// </para>
/// </summary>
/// <param name="ApplicationToken">Platform application token the gateway requires on every request.</param>
/// <param name="AccessToken">Bearer token the platform issued for this session.</param>
/// <param name="DisplayName">Principal name the platform reported.</param>
/// <param name="Capabilities">Capabilities the platform granted.</param>
/// <param name="ExpiresOnUtc">Instant the bearer token stops being accepted, as the platform reported it.</param>
public sealed record PiqStoredSession(
    string ApplicationToken,
    string AccessToken,
    string? DisplayName,
    IReadOnlyList<string> Capabilities,
    DateTimeOffset ExpiresOnUtc)
{
    /// <summary>Shape of the stored record; a record from another version is discarded rather than guessed at.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Version of the shape this record was written with.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>
    /// Whether the record can restore a session at <paramref name="now"/>: the right shape, both tokens present and the
    /// bearer token not yet expired. A record that fails any of these is cleared, never partially restored.
    /// </summary>
    /// <param name="now">Current instant, so the decision is testable without a clock.</param>
    /// <returns><c>true</c> when the record may restore a session.</returns>
    public bool IsUsable(DateTimeOffset now) =>
        Version == CurrentVersion
        && !string.IsNullOrWhiteSpace(ApplicationToken)
        && !string.IsNullOrWhiteSpace(AccessToken)
        && ExpiresOnUtc > now;
}
