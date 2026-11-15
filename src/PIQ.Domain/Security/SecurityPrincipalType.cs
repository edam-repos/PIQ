namespace PIQ.Domain.Security;

/// <summary>
/// The kind of principal interacting with the platform. PIQ treats human users, agents, background
/// services and external connectors as first-class security principals (PIQ 06, §3.4-§3.6).
/// </summary>
public enum SecurityPrincipalType
{
    /// <summary>Anonymous or unresolved caller.</summary>
    Anonymous = 0,

    /// <summary>Human analyst, portfolio manager, administrator or auditor.</summary>
    User = 1,

    /// <summary>One of the eight PIQ analytical agents.</summary>
    Agent = 2,

    /// <summary>Background service identity (scheduler, event processor, ...).</summary>
    Service = 3,

    /// <summary>External provider connector identity (Yahoo, Finnhub, SEC, FRED, News RSS, ...).</summary>
    Connector = 4,

    /// <summary>Platform-internal system identity.</summary>
    System = 5,
}
