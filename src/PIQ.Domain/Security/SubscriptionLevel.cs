namespace PIQ.Domain.Security;

/// <summary>
/// Locally configured subscription tier for the Default Security Provider
/// (PIQ 06, §3.11 - Local Subscription Profiles).
/// </summary>
public enum SubscriptionLevel
{
    /// <summary>Development and proof-of-concept deployments.</summary>
    Developer = 0,

    /// <summary>Community edition.</summary>
    Community = 1,

    /// <summary>Standard commercial subscription.</summary>
    Standard = 2,

    /// <summary>Professional commercial subscription.</summary>
    Professional = 3,

    /// <summary>Enterprise subscription with full entitlement scope.</summary>
    Enterprise = 4,
}
