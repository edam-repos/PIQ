using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Security;

/// <summary>
/// Built-in security provider for development, testing, proof-of-concept deployments, demonstrations
/// and standalone installations (PIQ 06, §3.11). Implements the same provider-agnostic contracts as
/// production security connectors so it can be replaced without touching business code, agents or
/// user experience.
/// </summary>
public sealed class DefaultSecurityProvider :
    ISecurityProvider,
    IAuthenticationProvider,
    IAuthorizationProvider,
    IAgentSecurityProvider
{
    /// <summary>Stable name of the provider.</summary>
    public const string DefaultProviderName = "DefaultSecurityProvider";

    private const int MaxAuditDetailLength = 512;

    private readonly DefaultSecurityOptions _options;
    private readonly ILogger<DefaultSecurityProvider> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentQueue<SecurityAuditEvent> _auditEvents = new();

    /// <summary>Creates the provider.</summary>
    /// <param name="options">Bound provider options.</param>
    /// <param name="logger">Logger for security diagnostics.</param>
    /// <param name="timeProvider">Clock abstraction used for credential expiry.</param>
    public DefaultSecurityProvider(
        IOptions<DefaultSecurityOptions> options,
        ILogger<DefaultSecurityProvider> logger,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider;

        CapabilityProfile = new SecurityProviderCapabilityProfile
        {
            ProviderName = DefaultProviderName,
            SupportedMethods =
            [
                AuthenticationMethod.LocalCredentials,
                AuthenticationMethod.ApiToken,
                AuthenticationMethod.AgentToken,
                AuthenticationMethod.ServiceAccount,
            ],
            SupportsMfa = false,
            SupportsSessionManagement = false,
            SupportsGroupIntegration = false,
            SupportsFederation = false,
            SupportsLicensing = true,
            SupportsDelegation = true,
            TokenLifetime = _options.TokenLifetime,
        };

        if (_options.DevelopmentMode)
        {
            _logger.LogWarning(
                "DefaultSecurityProvider is running in development mode for tenant '{TenantId}'. " +
                "Local credentials, agent credentials and development convenience features must not be enabled in production.",
                _options.TenantId);
        }
    }

    /// <inheritdoc />
    public string ProviderName => DefaultProviderName;

    /// <inheritdoc />
    public SecurityProviderCapabilityProfile CapabilityProfile { get; }

    /// <inheritdoc />
    public Task<ApplicationTokenValidationResult> ValidateApplicationTokenAsync(
        string? applicationToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(applicationToken))
        {
            RecordAudit(SecurityEventType.TokenValidation, succeeded: false, detail: "Application token was not supplied.");
            return Task.FromResult(ApplicationTokenValidationResult.Invalid("Application token is required."));
        }

        if (!FixedTimeEquals(applicationToken, _options.ApplicationToken))
        {
            RecordAudit(SecurityEventType.TokenValidation, succeeded: false, detail: "Application token was rejected.");
            return Task.FromResult(ApplicationTokenValidationResult.Invalid("Application token is not valid."));
        }

        RecordAudit(SecurityEventType.TokenValidation, succeeded: true, detail: "Application token validated.");

        return Task.FromResult(ApplicationTokenValidationResult.Valid(
            _options.TenantId,
            _options.Subscription,
            _timeProvider.GetUtcNow().Add(_options.TokenLifetime)));
    }

    /// <inheritdoc />
    public async Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var result = request.Method switch
        {
            AuthenticationMethod.LocalCredentials => AuthenticateLocalUser(request),
            AuthenticationMethod.ApiToken => AuthenticateApiKey(request),
            AuthenticationMethod.AgentToken => await AuthenticateAgentAsync(
                request.Token ?? string.Empty,
                cancellationToken).ConfigureAwait(false),
            AuthenticationMethod.Jwt => AuthenticationResult.Failure(
                "JWT validation is performed by the authentication middleware, not by the security provider."),
            _ => AuthenticationResult.Failure(
                $"Authentication method '{request.Method}' is not supported by {DefaultProviderName}."),
        };

        if (!result.Succeeded)
        {
            RecordAudit(
                SecurityEventType.AuthenticationFailed,
                succeeded: false,
                detail: result.FailureReason,
                principalName: request.UserName ?? request.TenantId);
        }

        return result;
    }

    /// <inheritdoc />
    public Task<AuthorizationResult> AuthorizeAsync(
        SecurityPrincipal principal,
        string capability,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(principal);
        cancellationToken.ThrowIfCancellationRequested();

        if (_options.EnforceTenantBinding &&
            principal.TenantId.Length > 0 &&
            _options.TenantId.Length > 0 &&
            !string.Equals(principal.TenantId, _options.TenantId, StringComparison.Ordinal))
        {
            return Task.FromResult(Deny(principal, capability, "Principal belongs to a different tenant."));
        }

        if (!principal.IsAuthenticated)
        {
            return Task.FromResult(Deny(principal, capability, "Principal is not authenticated."));
        }

        if (!PiqCapabilities.IsKnown(capability))
        {
            return Task.FromResult(Deny(principal, capability, $"Capability '{capability}' is not defined by the platform."));
        }

        return Task.FromResult(principal.HasCapability(capability)
            ? AuthorizationResult.Allow($"Capability '{capability}' is granted.")
            : Deny(principal, capability, $"Capability '{capability}' is not granted."));
    }

    /// <inheritdoc />
    public Task<IReadOnlySet<string>> GetGrantedCapabilitiesAsync(
        SecurityPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(principal);
        cancellationToken.ThrowIfCancellationRequested();

        var granted = principal.Capabilities
            .Where(principal.HasCapability)
            .ToHashSet(StringComparer.Ordinal);

        return Task.FromResult<IReadOnlySet<string>>(granted);
    }

    /// <inheritdoc />
    public Task<SecurityPrincipal?> FindPrincipalAsync(
        Guid principalId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (principalId == Guid.Empty)
        {
            return Task.FromResult<SecurityPrincipal?>(null);
        }

        foreach (var profile in PiqAgentIdentities.Defaults)
        {
            if (profile.PrincipalId == principalId)
            {
                return Task.FromResult<SecurityPrincipal?>(
                    PiqAgentIdentities.ToPrincipal(profile, _options.TenantId, _options.Subscription));
            }
        }

        foreach (var user in ResolveUsers())
        {
            if (UserPrincipalId(user) == principalId)
            {
                return Task.FromResult<SecurityPrincipal?>(ToPrincipal(user));
            }
        }

        return Task.FromResult<SecurityPrincipal?>(null);
    }

    /// <inheritdoc />
    public Task RecordAuditEventAsync(SecurityAuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditEvent);
        cancellationToken.ThrowIfCancellationRequested();

        Enqueue(auditEvent);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<SecurityAuditEvent>> GetAuditEventsAsync(
        int maxCount = 100,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var capacity = Math.Max(0, maxCount);
        IReadOnlyList<SecurityAuditEvent> events = _auditEvents
            .Reverse()
            .Take(capacity)
            .ToArray();

        return Task.FromResult(events);
    }

    /// <inheritdoc />
    public IReadOnlyList<AgentSecurityProfile> GetAgentProfiles() => PiqAgentIdentities.Defaults;

    /// <inheritdoc />
    public AgentSecurityProfile? FindAgentProfile(PiqAgentRole role)
    {
        foreach (var profile in PiqAgentIdentities.Defaults)
        {
            if (profile.Role == role)
            {
                return profile;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public Task<SecurityPrincipal?> GetAgentPrincipalAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var profile = FindAgentProfile(role);
        if (profile is null)
        {
            return Task.FromResult<SecurityPrincipal?>(null);
        }

        return Task.FromResult<SecurityPrincipal?>(
            PiqAgentIdentities.ToPrincipal(profile, _options.TenantId, _options.Subscription));
    }

    /// <inheritdoc />
    public Task<AuthenticationResult> AuthenticateAgentAsync(
        string agentToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_options.DevelopmentMode)
        {
            return Task.FromResult(AuthenticationResult.Failure(
                "Agent platform credentials are only available when development mode is enabled."));
        }

        var profile = ResolveAgentProfile(agentToken);
        if (profile is null)
        {
            return Task.FromResult(AuthenticationResult.Failure("Agent credential was not recognised."));
        }

        var principal = PiqAgentIdentities.ToPrincipal(profile, _options.TenantId, _options.Subscription);
        RecordAudit(
            SecurityEventType.Login,
            succeeded: true,
            detail: $"Agent '{profile.AgentName}' authenticated.",
            principalId: principal.PrincipalId,
            principalName: principal.Name);

        return Task.FromResult(AuthenticationResult.Success(
            principal,
            _timeProvider.GetUtcNow().Add(_options.TokenLifetime)));
    }

    private AuthenticationResult AuthenticateLocalUser(AuthenticationRequest request)
    {
        if (!_options.DevelopmentMode)
        {
            return AuthenticationResult.Failure("Local credential authentication requires development mode.");
        }

        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            return AuthenticationResult.Failure("User name and password are required.");
        }

        foreach (var user in ResolveUsers())
        {
            if (!string.Equals(user.UserName, request.UserName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!FixedTimeEquals(request.Password, user.Password))
            {
                return AuthenticationResult.Failure("Password is not valid.");
            }

            var principal = ToPrincipal(user);
            RecordAudit(
                SecurityEventType.Login,
                succeeded: true,
                detail: $"User '{user.UserName}' authenticated.",
                principalId: principal.PrincipalId,
                principalName: principal.Name);

            return AuthenticationResult.Success(
                principal,
                _timeProvider.GetUtcNow().Add(_options.TokenLifetime));
        }

        return AuthenticationResult.Failure("User is not recognised.");
    }

    private AuthenticationResult AuthenticateApiKey(AuthenticationRequest request)
    {
        if (!_options.DevelopmentMode)
        {
            return AuthenticationResult.Failure("API key authentication requires development mode.");
        }

        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            return AuthenticationResult.Failure("API key is required.");
        }

        foreach (var apiKey in _options.ApiKeys)
        {
            if (!FixedTimeEquals(request.ApiKey, apiKey))
            {
                continue;
            }

            var principal = new SecurityPrincipal
            {
                PrincipalId = DeterministicGuid.Create($"PIQ.Service.{request.TenantId ?? _options.TenantId}"),
                Name = "api-key",
                PrincipalType = SecurityPrincipalType.Service,
                TenantId = request.TenantId ?? _options.TenantId,
                Subscription = _options.Subscription,
                Capabilities = new HashSet<string>([PiqCapabilities.ProviderPublish], StringComparer.Ordinal),
                DeniedCapabilities = new HashSet<string>(PiqCapabilities.AgentDenied, StringComparer.Ordinal),
            };

            RecordAudit(
                SecurityEventType.Login,
                succeeded: true,
                detail: "Integration authenticated with an API key.",
                principalId: principal.PrincipalId,
                principalName: principal.Name);

            return AuthenticationResult.Success(
                principal,
                _timeProvider.GetUtcNow().Add(_options.TokenLifetime));
        }

        return AuthenticationResult.Failure("API key is not valid.");
    }

    private AgentSecurityProfile? ResolveAgentProfile(string agentToken)
    {
        if (string.IsNullOrWhiteSpace(agentToken))
        {
            return null;
        }

        var separatorIndex = agentToken.LastIndexOf(':');
        if (separatorIndex <= 0 || separatorIndex == agentToken.Length - 1)
        {
            return null;
        }

        var prefix = agentToken[..separatorIndex];
        var agentName = agentToken[(separatorIndex + 1)..];

        if (!string.Equals(prefix, _options.AgentTokenPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (var profile in PiqAgentIdentities.Defaults)
        {
            if (string.Equals(profile.AgentName, agentName, StringComparison.OrdinalIgnoreCase))
            {
                return profile;
            }
        }

        return Enum.TryParse<PiqAgentRole>(agentName, ignoreCase: true, out var role)
            ? FindAgentProfile(role)
            : null;
    }

    private SecurityPrincipal ToPrincipal(DefaultSecurityUser user)
    {
        var granted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var capability in user.Capabilities)
        {
            if (PiqCapabilities.IsKnown(capability))
            {
                granted.Add(capability);
            }
        }

        return new SecurityPrincipal
        {
            PrincipalId = UserPrincipalId(user),
            Name = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName : user.DisplayName,
            PrincipalType = SecurityPrincipalType.User,
            TenantId = _options.TenantId,
            Subscription = _options.Subscription,
            Capabilities = granted,
            DeniedCapabilities = new HashSet<string>(StringComparer.Ordinal),
        };
    }

    private static Guid UserPrincipalId(DefaultSecurityUser user) =>
        DeterministicGuid.Create($"PIQ.User.{user.UserName.ToLowerInvariant()}");

    private IReadOnlyList<DefaultSecurityUser> ResolveUsers() =>
        _options.Users.Count > 0 ? _options.Users.ToList() : DefaultSecurityUser.Defaults;

    private AuthorizationResult Deny(SecurityPrincipal principal, string capability, string reason)
    {
        RecordAudit(
            SecurityEventType.AccessViolation,
            succeeded: false,
            detail: reason,
            principalId: principal.PrincipalId == Guid.Empty ? null : principal.PrincipalId,
            principalName: principal.Name,
            capability: capability);

        return AuthorizationResult.Deny(reason);
    }

    private void RecordAudit(
        SecurityEventType eventType,
        bool succeeded,
        string? detail,
        Guid? principalId = null,
        string? principalName = null,
        string? capability = null)
    {
        Enqueue(new SecurityAuditEvent
        {
            EventType = eventType,
            Succeeded = succeeded,
            Detail = Truncate(detail),
            PrincipalId = principalId,
            PrincipalName = principalName,
            Capability = capability,
        });
    }

    private void Enqueue(SecurityAuditEvent auditEvent)
    {
        _auditEvents.Enqueue(auditEvent);

        var capacity = Math.Max(1, _options.AuditCapacity);
        while (_auditEvents.Count > capacity && _auditEvents.TryDequeue(out _))
        {
        }
    }

    private static string? Truncate(string? detail) =>
        detail is null || detail.Length <= MaxAuditDetailLength ? detail : detail[..MaxAuditDetailLength];

    private static bool FixedTimeEquals(string? left, string? right)
    {
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
        {
            return false;
        }

        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);

        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
