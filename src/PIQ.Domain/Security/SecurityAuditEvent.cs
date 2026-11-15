namespace PIQ.Domain.Security;

/// <summary>
/// Categories of auditable security activity (PIQ 06, §3.9 - Auditing and Security Events).
/// </summary>
public enum SecurityEventType
{
    /// <summary>A principal authenticated successfully.</summary>
    Login = 0,

    /// <summary>A principal ended its session.</summary>
    Logout = 1,

    /// <summary>A permission or capability assignment changed.</summary>
    PermissionChange = 2,

    /// <summary>A platform or bearer token was validated.</summary>
    TokenValidation = 3,

    /// <summary>A connector identity was registered or refreshed.</summary>
    ConnectorRegistration = 4,

    /// <summary>An agent ran under its managed identity.</summary>
    AgentExecution = 5,

    /// <summary>An authentication attempt failed.</summary>
    AuthenticationFailed = 6,

    /// <summary>An authorization check denied access.</summary>
    AccessViolation = 7,
}

/// <summary>
/// An auditable security event. Phase 1 records events in the local audit sink of the active
/// security provider; the dedicated PIQ Security Event Repository is deferred (see backlog).
/// </summary>
public sealed record SecurityAuditEvent
{
    /// <summary>Unique identifier of the event.</summary>
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>Timestamp of the event in UTC.</summary>
    public DateTimeOffset OccurredOnUtc { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Category of the event.</summary>
    public required SecurityEventType EventType { get; init; }

    /// <summary>Principal the event concerns, when known.</summary>
    public Guid? PrincipalId { get; init; }

    /// <summary>Name of the principal the event concerns, when known.</summary>
    public string? PrincipalName { get; init; }

    /// <summary>Capability under evaluation, when the event is an authorization decision.</summary>
    public string? Capability { get; init; }

    /// <summary>Whether the audited action succeeded.</summary>
    public required bool Succeeded { get; init; }

    /// <summary>Human-readable detail, including failure reasons.</summary>
    public string? Detail { get; init; }
}
