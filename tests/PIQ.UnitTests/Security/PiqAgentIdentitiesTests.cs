using PIQ.Domain.Security;

namespace PIQ.UnitTests.Security;

public sealed class PiqAgentIdentitiesTests
{
    [Fact]
    public void Defaults_ProvisionExactlyTheEightBaselineAgents()
    {
        Assert.Equal(8, PiqAgentIdentities.Defaults.Count);
        Assert.Equal(
            Enum.GetValues<PiqAgentRole>().Where(role => role != PiqAgentRole.Platform).Order().ToArray(),
            PiqAgentIdentities.Defaults.Select(profile => profile.Role).Order().ToArray());
    }

    [Fact]
    public void Defaults_UseDistinctStablePrincipalIdentifiers()
    {
        var first = PiqAgentIdentities.Defaults.Select(profile => profile.PrincipalId).ToArray();
        var second = PiqAgentIdentities.Defaults.Select(profile => profile.PrincipalId).ToArray();

        Assert.Equal(first, second);
        Assert.Equal(first.Length, first.Distinct().Count());
        Assert.DoesNotContain(Guid.Empty, first);
    }

    [Fact]
    public void Defaults_UseDistinctAgentNames()
    {
        var names = PiqAgentIdentities.Defaults.Select(profile => profile.AgentName).ToArray();

        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Assert.All(names, name => Assert.EndsWith("Agent", name, StringComparison.Ordinal));
    }

    [Fact]
    public void Defaults_NeverGrantAdministrativeCapabilitiesToAgents()
    {
        string[] administrativeCapabilities =
        [
            PiqCapabilities.AdministrationManage,
            PiqCapabilities.UserCreate,
            PiqCapabilities.LicenseModify,
        ];

        foreach (var profile in PiqAgentIdentities.Defaults)
        {
            foreach (var capability in administrativeCapabilities)
            {
                Assert.DoesNotContain(capability, profile.Capabilities);
                Assert.Contains(capability, profile.DeniedCapabilities);
            }
        }
    }

    [Fact]
    public void Defaults_GrantOnlyKnownCapabilities()
    {
        foreach (var profile in PiqAgentIdentities.Defaults)
        {
            Assert.All(profile.Capabilities, capability => Assert.True(PiqCapabilities.IsKnown(capability)));
        }
    }

    [Fact]
    public void RiskAnalyst_IsLimitedToRiskAndAnalyticsScope()
    {
        var profile = PiqAgentIdentities.Get(PiqAgentRole.RiskAnalyst);

        Assert.Contains(PiqCapabilities.RiskExecute, profile.Capabilities);
        Assert.Contains(PiqCapabilities.OpportunityRead, profile.Capabilities);
        Assert.DoesNotContain(PiqCapabilities.ThesisModify, profile.Capabilities);
    }

    [Fact]
    public void ToPrincipal_ProjectsCapabilitiesAndDenials()
    {
        var profile = PiqAgentIdentities.Get(PiqAgentRole.ThesisGuardian);

        var principal = PiqAgentIdentities.ToPrincipal(profile, "piq-test");

        Assert.Equal(SecurityPrincipalType.Agent, principal.PrincipalType);
        Assert.Equal("piq-test", principal.TenantId);
        Assert.True(principal.HasCapability(PiqCapabilities.ThesisModify));
        Assert.False(principal.HasCapability(PiqCapabilities.AdministrationManage));
        Assert.True(principal.IsAuthenticated);
    }

    [Fact]
    public void Get_ForUndefinedRole_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PiqAgentIdentities.Get((PiqAgentRole)99));
    }
}
