namespace PIQ.Client.Shared;

/// <summary>
/// The one-word label the top banner shows for the signed-in principal (<c>WAVE-3.15</c>, <c>DEC-139</c>).
/// <para>
/// "Signed in as Development Analyst" does not fit a status bar, and the lead asked for a single short word. The
/// platform's development identities are named <c>Development Analyst</c>, <c>Development PM</c> and
/// <c>Development Admin</c>; a person's display name falls back to its first word. The full name stays one click away in
/// the user menu, so nothing is lost — this is a presentation function, not a stored value.
/// </para>
/// </summary>
public static class PiqDisplayName
{
    private const string DevelopmentPrefix = "Development";
    private const string Fallback = "Account";

    /// <summary>Shortens a display name to one word, dropping a leading <c>Development</c>.</summary>
    /// <param name="displayName">The principal name the platform reported, possibly blank.</param>
    /// <returns>One word, or <c>Account</c> when there is nothing to shorten.</returns>
    public static string Short(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Fallback;
        }

        var words = displayName.Split(
            [' ', '\t', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (words.Length == 0)
        {
            return Fallback;
        }

        var first = words[0].Equals(DevelopmentPrefix, StringComparison.OrdinalIgnoreCase) && words.Length > 1 ? 1 : 0;

        return words[first];
    }
}
