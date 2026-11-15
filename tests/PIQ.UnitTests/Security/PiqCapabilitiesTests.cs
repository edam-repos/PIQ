using PIQ.Domain.Security;

namespace PIQ.UnitTests.Security;

public sealed class PiqCapabilitiesTests
{
    [Fact]
    public void All_ContainsEveryDocumentedCapability()
    {
        string[] documentedCapabilities =
        [
            "Opportunity.Read",
            "Opportunity.Update",
            "Thesis.Read",
            "Thesis.Modify",
            "Analytics.Execute",
            "Provider.Publish",
            "Agent.Execute",
            "Administration.Manage",
        ];

        foreach (var capability in documentedCapabilities)
        {
            Assert.Contains(capability, PiqCapabilities.All);
        }
    }

    [Fact]
    public void All_HasNoDuplicatesAndIsOrdinalSafe()
    {
        Assert.Equal(PiqCapabilities.All.Count, PiqCapabilities.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void AgentDenied_ContainsAdministrativeCapabilitiesOnly()
    {
        Assert.Equal(3, PiqCapabilities.AgentDenied.Count);
        Assert.Contains(PiqCapabilities.AdministrationManage, PiqCapabilities.AgentDenied);
        Assert.Contains(PiqCapabilities.UserCreate, PiqCapabilities.AgentDenied);
        Assert.Contains(PiqCapabilities.LicenseModify, PiqCapabilities.AgentDenied);
    }

    [Theory]
    [InlineData("Opportunity.Read", true)]
    [InlineData("Thesis.Modify", true)]
    [InlineData("opportunity.read", false)]
    [InlineData("Opportunity.Delete", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsKnown_RecognisesOnlyPlatformCapabilities(string? capability, bool expected)
    {
        Assert.Equal(expected, PiqCapabilities.IsKnown(capability));
    }

    [Fact]
    public void HasCapability_HonoursDeniedCapabilities()
    {
        var principal = new SecurityPrincipal
        {
            PrincipalId = Guid.NewGuid(),
            Name = "analyst",
            PrincipalType = SecurityPrincipalType.User,
            TenantId = "piq-test",
            Capabilities = new HashSet<string>([PiqCapabilities.OpportunityRead, PiqCapabilities.ThesisRead], StringComparer.Ordinal),
            DeniedCapabilities = new HashSet<string>([PiqCapabilities.ThesisRead], StringComparer.Ordinal),
        };

        Assert.True(principal.HasCapability(PiqCapabilities.OpportunityRead));
        Assert.False(principal.HasCapability(PiqCapabilities.ThesisRead));
    }

    [Fact]
    public void Anonymous_Principal_IsNotAuthenticated()
    {
        Assert.False(SecurityPrincipal.Anonymous.IsAuthenticated);
        Assert.Equal(SecurityPrincipalType.Anonymous, SecurityPrincipal.Anonymous.PrincipalType);
        Assert.False(SecurityPrincipal.Anonymous.HasCapability(PiqCapabilities.OpportunityRead));
    }
}
