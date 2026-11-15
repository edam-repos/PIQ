namespace PIQ.Domain.Security;

/// <summary>
/// The default managed identities provisioned for the eight PIQ agents
/// (PIQ 06, §3.11 - Agent Development Support; docs/project-specifications.md §5.1).
/// Each agent receives least-privilege capabilities and is always denied administrative
/// capabilities (PIQ 06, §3.4).
/// </summary>
public static class PiqAgentIdentities
{
    private static readonly IReadOnlyList<AgentSecurityProfile> Profiles =
    [
        Create(
            PiqAgentRole.OpportunityAnalyst,
            "OpportunityAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.OpportunityUpdate,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.ThesisGuardian,
            "ThesisGuardianAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.ThesisRead,
            PiqCapabilities.ThesisModify,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.RiskAnalyst,
            "RiskAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.RiskExecute,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.NewsAnalyst,
            "NewsAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.IndustryAnalyst,
            "IndustryAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.EventAnalyst,
            "EventAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.OpportunityUpdate,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.PerformanceAnalyst,
            "PerformanceAnalystAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.AnalyticsExecute),

        Create(
            PiqAgentRole.Historian,
            "HistorianAgent",
            PiqCapabilities.OpportunityRead,
            PiqCapabilities.ThesisRead,
            PiqCapabilities.AnalyticsExecute),
    ];

    /// <summary>All default agent security profiles.</summary>
    public static IReadOnlyList<AgentSecurityProfile> Defaults => Profiles;

    /// <summary>Returns the default profile for the supplied agent role.</summary>
    /// <param name="role">Agent role to resolve.</param>
    /// <exception cref="ArgumentOutOfRangeException">The role has no default profile.</exception>
    public static AgentSecurityProfile Get(PiqAgentRole role)
    {
        foreach (var profile in Profiles)
        {
            if (profile.Role == role)
            {
                return profile;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(role), role, "No default agent identity is defined for the role.");
    }

    /// <summary>Builds the canonical security principal for an agent profile within a tenant.</summary>
    /// <param name="profile">Agent profile to project.</param>
    /// <param name="tenantId">Tenant the agent identity is bound to.</param>
    /// <param name="subscription">Subscription tier under which the agent operates.</param>
    public static SecurityPrincipal ToPrincipal(
        AgentSecurityProfile profile,
        string tenantId,
        SubscriptionLevel subscription = SubscriptionLevel.Developer)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return new SecurityPrincipal
        {
            PrincipalId = profile.PrincipalId,
            Name = profile.AgentName,
            PrincipalType = SecurityPrincipalType.Agent,
            TenantId = tenantId,
            Subscription = subscription,
            Capabilities = new HashSet<string>(profile.Capabilities, StringComparer.Ordinal),
            DeniedCapabilities = new HashSet<string>(profile.DeniedCapabilities, StringComparer.Ordinal),
            AgentRole = profile.Role,
        };
    }

    private static AgentSecurityProfile Create(PiqAgentRole role, string agentName, params string[] capabilities) =>
        new()
        {
            Role = role,
            AgentName = agentName,
            PrincipalId = DeterministicGuid.Create($"PIQ.Agent.{agentName}"),
            Capabilities = capabilities,
            DeniedCapabilities = PiqCapabilities.AgentDenied,
        };
}
