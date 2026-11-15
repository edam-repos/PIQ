using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Security;

/// <summary>
/// Produces stable identifiers from a natural key so that default identities keep the same principal
/// id across restarts, databases and environments.
/// </summary>
public static class DeterministicGuid
{
    /// <summary>Creates a version-stable GUID from the supplied natural key.</summary>
    /// <param name="value">Natural key, for example a principal or agent name.</param>
    /// <returns>A deterministic <see cref="Guid"/> derived from the key.</returns>
    public static Guid Create(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return new Guid(hash.AsSpan(0, 16));
    }
}
