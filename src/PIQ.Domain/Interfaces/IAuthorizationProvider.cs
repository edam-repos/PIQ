using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Centralized capability-based authorization contract (PIQ 06, §3.3). Both human users and
/// automated services are authorized through this single interface so that security remains
/// provider-independent.
/// </summary>
public interface IAuthorizationProvider
{
    /// <summary>Decides whether the principal may perform the requested capability.</summary>
    /// <param name="principal">Authenticated principal under evaluation.</param>
    /// <param name="capability">Capability required, for example <see cref="PiqCapabilities.ThesisModify"/>.</param>
    /// <param name="cancellationToken">Cancellation token for the decision.</param>
    Task<AuthorizationResult> AuthorizeAsync(
        SecurityPrincipal principal,
        string capability,
        CancellationToken cancellationToken = default);

    /// <summary>Enumerates the capabilities currently granted to the principal.</summary>
    /// <param name="principal">Authenticated principal under evaluation.</param>
    /// <param name="cancellationToken">Cancellation token for the lookup.</param>
    Task<IReadOnlySet<string>> GetGrantedCapabilitiesAsync(
        SecurityPrincipal principal,
        CancellationToken cancellationToken = default);
}
