using System.Security.Claims;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Security;

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void ToSecurityPrincipal_WithoutAuthentication_ReturnsAnonymous()
    {
        Assert.Equal(SecurityPrincipal.Anonymous, new ClaimsPrincipal(new ClaimsIdentity()).ToSecurityPrincipal());
        Assert.Equal(SecurityPrincipal.Anonymous, ((ClaimsPrincipal?)null).ToSecurityPrincipal());
    }

    [Fact]
    public void ToSecurityPrincipal_MapsPiqCapabilityClaims()
    {
        var claimsPrincipal = CreatePrincipal(
            new Claim(PiqClaims.Capability, PiqCapabilities.OpportunityRead),
            new Claim(PiqClaims.Capability, PiqCapabilities.ThesisModify),
            new Claim(ClaimTypes.Name, "Ada Analyst"));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.True(principal.IsAuthenticated);
        Assert.Equal("Ada Analyst", principal.Name);
        Assert.True(principal.HasCapability(PiqCapabilities.OpportunityRead));
        Assert.True(principal.HasCapability(PiqCapabilities.ThesisModify));
    }

    [Fact]
    public void ToSecurityPrincipal_MapsEntraApplicationRolesToCapabilities()
    {
        var claimsPrincipal = CreatePrincipal(
            new Claim(PiqClaims.Roles, PiqCapabilities.AgentExecute),
            new Claim(ClaimTypes.Role, PiqCapabilities.ThesisRead));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.True(principal.HasCapability(PiqCapabilities.AgentExecute));
        Assert.True(principal.HasCapability(PiqCapabilities.ThesisRead));
    }

    [Fact]
    public void ToSecurityPrincipal_MapsOAuthScopesToCapabilities()
    {
        var claimsPrincipal = CreatePrincipal(
            new Claim(PiqClaims.Scope, $"openid profile {PiqCapabilities.AnalyticsExecute} {PiqCapabilities.RiskExecute}"));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.True(principal.HasCapability(PiqCapabilities.AnalyticsExecute));
        Assert.True(principal.HasCapability(PiqCapabilities.RiskExecute));

        // Non-capability scopes are ignored rather than treated as permissions.
        Assert.False(principal.HasCapability("openid"));
    }

    [Fact]
    public void ToSecurityPrincipal_IgnoresUnknownCapabilityClaims()
    {
        var claimsPrincipal = CreatePrincipal(new Claim(PiqClaims.Capability, "Opportunity.TakeOverPlatform"));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.Empty(principal.Capabilities);
    }

    [Fact]
    public void ToSecurityPrincipal_MapsTenantSubscriptionAndAgentRole()
    {
        var claimsPrincipal = CreatePrincipal(
            new Claim(PiqClaims.PrincipalId, "8d1f2e2c-8c56-4a4d-9a1d-2a5f9d1f0b11"),
            new Claim(PiqClaims.Tenant, "contoso"),
            new Claim(PiqClaims.Subscription, nameof(SubscriptionLevel.Enterprise)),
            new Claim(PiqClaims.PrincipalType, nameof(SecurityPrincipalType.Agent)),
            new Claim(PiqClaims.AgentRole, nameof(PiqAgentRole.Historian)));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.Equal(Guid.Parse("8d1f2e2c-8c56-4a4d-9a1d-2a5f9d1f0b11"), principal.PrincipalId);
        Assert.Equal("contoso", principal.TenantId);
        Assert.Equal(SubscriptionLevel.Enterprise, principal.Subscription);
        Assert.Equal(SecurityPrincipalType.Agent, principal.PrincipalType);
        Assert.Equal(PiqAgentRole.Historian, principal.AgentRole);
    }

    [Fact]
    public void ToSecurityPrincipal_HonoursDeniedCapabilityClaims()
    {
        var claimsPrincipal = CreatePrincipal(
            new Claim(PiqClaims.Capability, PiqCapabilities.AdministrationManage),
            new Claim(PiqClaims.DeniedCapability, PiqCapabilities.AdministrationManage));

        var principal = claimsPrincipal.ToSecurityPrincipal();

        Assert.False(principal.HasCapability(PiqCapabilities.AdministrationManage));
    }

    [Fact]
    public void ToSecurityPrincipal_DerivesStableIdentifierFromName()
    {
        var first = CreatePrincipal(new Claim(ClaimTypes.Name, "stable-user")).ToSecurityPrincipal();
        var second = CreatePrincipal(new Claim(ClaimTypes.Name, "stable-user")).ToSecurityPrincipal();

        Assert.Equal(first.PrincipalId, second.PrincipalId);
        Assert.NotEqual(Guid.Empty, first.PrincipalId);
    }

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Test"));
}
