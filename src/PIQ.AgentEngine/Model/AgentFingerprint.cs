using System.Security.Cryptography;
using System.Text;

namespace PIQ.AgentEngine.Model;

/// <summary>
/// Digests for everything the agent layer records about a turn: the request that was asked, the answer that came
/// back and the evidence the answer was attached to.
/// </summary>
/// <remarks>
/// A fingerprint here hashes content and never the clock (<c>DEC-039</c>): the same prompt over the same evidence must
/// produce the same digest tomorrow, or "which explanation explained which number" becomes a question about time
/// rather than about evidence (<c>DEC-036</c>).
/// </remarks>
public static class AgentFingerprint
{
    /// <summary>Hex SHA-256 digest of the supplied text, lower case so digests compare as written.</summary>
    /// <param name="value">Text to digest.</param>
    /// <returns>64 lower-case hex characters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    public static string Digest(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>First <paramref name="length"/> characters of a digest, for a message a human reads.</summary>
    /// <param name="digest">Digest to shorten.</param>
    /// <param name="length">Characters to keep.</param>
    internal static string Shorten(string digest, int length) =>
        digest.Length <= length ? digest : digest[..length];
}
