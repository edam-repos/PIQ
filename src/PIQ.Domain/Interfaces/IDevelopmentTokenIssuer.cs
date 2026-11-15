using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Development-only convenience for issuing short-lived bearer tokens for local users, agent
/// identities and simulated entitlements (PIQ 06, §3.11 - Development Convenience Features).
/// Implementations must be disabled outside development or demonstration environments.
/// </summary>
public interface IDevelopmentTokenIssuer
{
    /// <summary>Whether development token issuance is enabled in the current environment.</summary>
    bool IsEnabled { get; }

    /// <summary>Lifetime applied to issued development tokens.</summary>
    TimeSpan TokenLifetime { get; }

    /// <summary>Issues a signed bearer token that carries the principal's identity and capabilities.</summary>
    /// <param name="principal">Principal to encode into the token.</param>
    /// <returns>The signed JWT.</returns>
    string IssueToken(SecurityPrincipal principal);
}
