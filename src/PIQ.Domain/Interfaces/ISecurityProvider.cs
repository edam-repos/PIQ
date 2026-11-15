using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// The security connector gateway (PIQ 06, §3.0-§3.1). Every caller - human, agent, service or
/// connector - passes platform credential validation before authentication or business processing.
/// </summary>
public interface ISecurityProvider
{
    /// <summary>Name of the active security provider.</summary>
    string ProviderName { get; }

    /// <summary>Capability profile published by the provider (PIQ 06, §3.7).</summary>
    SecurityProviderCapabilityProfile CapabilityProfile { get; }

    /// <summary>
    /// First security checkpoint: validates the application, API, license or subscription token
    /// presented by the caller (PIQ 06, §3.1).
    /// </summary>
    /// <param name="applicationToken">Platform credential presented by the caller.</param>
    /// <param name="cancellationToken">Cancellation token for the validation call.</param>
    Task<ApplicationTokenValidationResult> ValidateApplicationTokenAsync(
        string? applicationToken,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves a previously authenticated principal by identifier.</summary>
    /// <param name="principalId">Stable principal identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the lookup.</param>
    Task<SecurityPrincipal?> FindPrincipalAsync(
        Guid principalId,
        CancellationToken cancellationToken = default);

    /// <summary>Records a security event in the provider audit sink (PIQ 06, §3.9).</summary>
    /// <param name="auditEvent">Event to record.</param>
    /// <param name="cancellationToken">Cancellation token for the write.</param>
    Task RecordAuditEventAsync(SecurityAuditEvent auditEvent, CancellationToken cancellationToken = default);

    /// <summary>Reads the most recent security events from the provider audit sink.</summary>
    /// <param name="maxCount">Maximum number of events to return, newest first.</param>
    /// <param name="cancellationToken">Cancellation token for the read.</param>
    Task<IReadOnlyList<SecurityAuditEvent>> GetAuditEventsAsync(
        int maxCount = 100,
        CancellationToken cancellationToken = default);
}
