using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Pluggable authentication contract (PIQ 06, §3.2). Implemented by the Default Security Provider
/// for local development and by production providers such as Microsoft Entra ID, Auth0 or Okta.
/// Application code depends on this abstraction only.
/// </summary>
public interface IAuthenticationProvider
{
    /// <summary>Authenticates the supplied credential material.</summary>
    /// <param name="request">Credential material and the method that produced it.</param>
    /// <param name="cancellationToken">Cancellation token for the authentication call.</param>
    Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default);
}
