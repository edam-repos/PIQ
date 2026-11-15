namespace PIQ.Domain.Security;

/// <summary>
/// Capability-based permission vocabulary. PIQ authorizes on capabilities rather than roles alone
/// (PIQ 06, §3.3 - Authorization Services), so both human users and automated services are governed
/// by the same fine-grained model.
/// </summary>
public static class PiqCapabilities
{
    /// <summary>Read opportunities, their canonical profile and history.</summary>
    public const string OpportunityRead = "Opportunity.Read";

    /// <summary>Create or update opportunity records.</summary>
    public const string OpportunityUpdate = "Opportunity.Update";

    /// <summary>Read investment theses, assumptions and health scores.</summary>
    public const string ThesisRead = "Thesis.Read";

    /// <summary>Create, adjust or retire investment theses and assumptions.</summary>
    public const string ThesisModify = "Thesis.Modify";

    /// <summary>Execute analytics, scoring and expectation governance computations.</summary>
    public const string AnalyticsExecute = "Analytics.Execute";

    /// <summary>Perform risk analysis across position, portfolio, thesis and event domains.</summary>
    public const string RiskExecute = "Risk.Execute";

    /// <summary>Publish normalized data from a provider connector into the platform.</summary>
    public const string ProviderPublish = "Provider.Publish";

    /// <summary>Invoke a PIQ agent and consume its analytical output.</summary>
    public const string AgentExecute = "Agent.Execute";

    /// <summary>Administer platform configuration, users and providers.</summary>
    public const string AdministrationManage = "Administration.Manage";

    /// <summary>Create platform users or principals.</summary>
    public const string UserCreate = "User.Create";

    /// <summary>Modify licensing, subscription and entitlement configuration.</summary>
    public const string LicenseModify = "License.Modify";

    /// <summary>Every capability defined by the platform.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        OpportunityRead,
        OpportunityUpdate,
        ThesisRead,
        ThesisModify,
        AnalyticsExecute,
        RiskExecute,
        ProviderPublish,
        AgentExecute,
        AdministrationManage,
        UserCreate,
        LicenseModify,
    ];

    /// <summary>Capabilities that no automated agent may ever hold (PIQ 06, §3.4).</summary>
    public static IReadOnlyList<string> AgentDenied { get; } =
    [
        AdministrationManage,
        UserCreate,
        LicenseModify,
    ];

    /// <summary>Returns whether the supplied string is a capability known to the platform.</summary>
    public static bool IsKnown(string? capability) =>
        !string.IsNullOrWhiteSpace(capability) &&
        All.Contains(capability, StringComparer.Ordinal);
}
