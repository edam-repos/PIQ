using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Security;

namespace PIQ.UnitTests.Security;

public sealed class DefaultSecurityProviderTests
{
    private const string ApplicationToken = "unit-test-application-token";

    [Fact]
    public async Task ValidateApplicationTokenAsync_WithConfiguredToken_ReturnsValidResult()
    {
        var provider = CreateProvider();

        var result = await provider.ValidateApplicationTokenAsync(ApplicationToken);

        Assert.True(result.IsValid);
        Assert.Equal("piq-test", result.TenantId);
        Assert.Equal(SubscriptionLevel.Developer, result.Subscription);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("wrong-token")]
    public async Task ValidateApplicationTokenAsync_WithMissingOrWrongToken_ReturnsInvalidResult(string token)
    {
        var provider = CreateProvider();

        var result = await provider.ValidateApplicationTokenAsync(token);

        Assert.False(result.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
    }

    [Fact]
    public async Task AuthenticateAsync_WithLocalCredentials_ReturnsPrincipalWithConfiguredCapabilities()
    {
        var provider = CreateProvider();

        var result = await provider.AuthenticateAsync(new AuthenticationRequest
        {
            Method = AuthenticationMethod.LocalCredentials,
            UserName = "analyst",
            Password = "piq-test-analyst-password",
        });

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.Equal(SecurityPrincipalType.User, result.Principal!.PrincipalType);
        Assert.True(result.Principal.HasCapability(PiqCapabilities.OpportunityRead));
        Assert.False(result.Principal.HasCapability(PiqCapabilities.ThesisModify));
    }

    [Fact]
    public async Task AuthenticateAsync_WithWrongPassword_Fails()
    {
        var provider = CreateProvider();

        var result = await provider.AuthenticateAsync(new AuthenticationRequest
        {
            Method = AuthenticationMethod.LocalCredentials,
            UserName = "analyst",
            Password = "not-the-password",
        });

        Assert.False(result.Succeeded);
        Assert.Null(result.Principal);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenNoUsersAreConfigured_RejectsTheOldBuiltInCredentials()
    {
        // No compiled identities: an unconfigured provider knows nobody, not even the historical dev users.
        var provider = CreateProvider(new DefaultSecurityOptions
        {
            ApplicationToken = ApplicationToken,
            TenantId = "piq-test",
            DevelopmentMode = true,
            EnableDevelopmentConvenience = true,
        });

        var result = await provider.AuthenticateAsync(new AuthenticationRequest
        {
            Method = AuthenticationMethod.LocalCredentials,
            UserName = "analyst",
            Password = "piq-test-analyst-password",
        });

        Assert.False(result.Succeeded);
        Assert.Null(result.Principal);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenDevelopmentModeDisabled_RejectsLocalCredentials()
    {
        var provider = CreateProvider(new DefaultSecurityOptions
        {
            ApplicationToken = ApplicationToken,
            TenantId = "piq-test",
            DevelopmentMode = false,

            // Local user management is disabled outside development mode, so the default users are unreachable.
        });

        var result = await provider.AuthenticateAsync(new AuthenticationRequest
        {
            Method = AuthenticationMethod.LocalCredentials,
            UserName = "admin",
            Password = "piq-test-admin-password",
        });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AuthorizeAsync_WithGrantedCapability_Allows()
    {
        var provider = CreateProvider();
        var principal = await GetAgentPrincipalAsync(provider, PiqAgentRole.RiskAnalyst);

        var result = await provider.AuthorizeAsync(principal, PiqCapabilities.RiskExecute);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public async Task AuthorizeAsync_WithoutGrantedCapability_Denies()
    {
        var provider = CreateProvider();
        var principal = await GetAgentPrincipalAsync(provider, PiqAgentRole.RiskAnalyst);

        var result = await provider.AuthorizeAsync(principal, PiqCapabilities.AdministrationManage);

        Assert.False(result.IsAllowed);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
    }

    [Fact]
    public async Task AuthorizeAsync_WithUnknownCapability_Denies()
    {
        var provider = CreateProvider();
        var principal = await GetAgentPrincipalAsync(provider, PiqAgentRole.RiskAnalyst);

        var result = await provider.AuthorizeAsync(principal, "Opportunity.DeleteEverything");

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenCapabilityIsAlsoDenied_DenialWins()
    {
        var provider = CreateProvider();
        var principal = new SecurityPrincipal
        {
            PrincipalId = Guid.NewGuid(),
            Name = "conflicted-agent",
            PrincipalType = SecurityPrincipalType.Agent,
            TenantId = "piq-test",
            Capabilities = new HashSet<string>([PiqCapabilities.ThesisModify], StringComparer.Ordinal),
            DeniedCapabilities = new HashSet<string>([PiqCapabilities.ThesisModify], StringComparer.Ordinal),
        };

        var result = await provider.AuthorizeAsync(principal, PiqCapabilities.ThesisModify);

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task AuthorizeAsync_ForAnonymousPrincipal_Denies()
    {
        var provider = CreateProvider();

        var result = await provider.AuthorizeAsync(SecurityPrincipal.Anonymous, PiqCapabilities.OpportunityRead);

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public async Task AuthenticateAgentAsync_WithProvisionedAgentCredential_ReturnsAgentPrincipal()
    {
        var provider = CreateProvider();

        var result = await provider.AuthenticateAgentAsync("piq-agent-token:RiskAnalystAgent");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);
        Assert.Equal(SecurityPrincipalType.Agent, result.Principal!.PrincipalType);
        Assert.Equal(PiqAgentRole.RiskAnalyst, result.Principal.AgentRole);
        Assert.True(result.Principal.HasCapability(PiqCapabilities.RiskExecute));
        Assert.False(result.Principal.HasCapability(PiqCapabilities.AdministrationManage));
    }

    [Theory]
    [InlineData("piq-agent-token:NotAnAgent")]
    [InlineData("wrong-prefix:RiskAnalystAgent")]
    [InlineData("no-separator")]
    [InlineData("")]
    public async Task AuthenticateAgentAsync_WithUnrecognisedCredential_Fails(string credential)
    {
        var provider = CreateProvider();

        var result = await provider.AuthenticateAgentAsync(credential);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AuthenticateAgentAsync_WhenDevelopmentModeDisabled_Fails()
    {
        var provider = CreateProvider(new DefaultSecurityOptions
        {
            ApplicationToken = ApplicationToken,
            TenantId = "piq-test",
            DevelopmentMode = false,
        });

        var result = await provider.AuthenticateAgentAsync("piq-agent-token:RiskAnalystAgent");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task GetAgentPrincipalAsync_ForEveryRole_ReturnsAgentPrincipal()
    {
        var provider = CreateProvider();

        // The platform sender (WAVE-6.1) is not an agent and has no principal; every agent role does.
        foreach (var role in Enum.GetValues<PiqAgentRole>().Where(role => role != PiqAgentRole.Platform))
        {
            var principal = await provider.GetAgentPrincipalAsync(role);

            Assert.NotNull(principal);
            Assert.Equal(SecurityPrincipalType.Agent, principal!.PrincipalType);
            Assert.Equal(role, principal.AgentRole);
        }
    }

    [Fact]
    public async Task FindPrincipalAsync_ForAgentIdentity_ReturnsPrincipal()
    {
        var provider = CreateProvider();
        var profile = PiqAgentIdentities.Get(PiqAgentRole.Historian);

        var principal = await provider.FindPrincipalAsync(profile.PrincipalId);

        Assert.NotNull(principal);
        Assert.Equal(profile.AgentName, principal!.Name);
    }

    [Fact]
    public async Task FindPrincipalAsync_ForUnknownIdentity_ReturnsNull()
    {
        var provider = CreateProvider();

        Assert.Null(await provider.FindPrincipalAsync(Guid.NewGuid()));
        Assert.Null(await provider.FindPrincipalAsync(Guid.Empty));
    }

    [Fact]
    public async Task ValidateApplicationTokenAsync_WhenRejected_RecordsAuditEvent()
    {
        var provider = CreateProvider();

        await provider.ValidateApplicationTokenAsync("wrong-token");
        var events = await provider.GetAuditEventsAsync();

        var auditEvent = Assert.Single(events);
        Assert.Equal(SecurityEventType.TokenValidation, auditEvent.EventType);
        Assert.False(auditEvent.Succeeded);
    }

    [Fact]
    public async Task GetGrantedCapabilitiesAsync_ExcludesDeniedCapabilities()
    {
        var provider = CreateProvider();
        var principal = await GetAgentPrincipalAsync(provider, PiqAgentRole.ThesisGuardian);

        var granted = await provider.GetGrantedCapabilitiesAsync(principal);

        Assert.Contains(PiqCapabilities.ThesisModify, granted);
        Assert.DoesNotContain(PiqCapabilities.AdministrationManage, granted);
    }

    private static async Task<SecurityPrincipal> GetAgentPrincipalAsync(
        DefaultSecurityProvider provider,
        PiqAgentRole role)
    {
        var principal = await provider.GetAgentPrincipalAsync(role);
        Assert.NotNull(principal);
        return principal!;
    }

    private static DefaultSecurityProvider CreateProvider(DefaultSecurityOptions? options = null) =>
        new(
            Options.Create(options ?? new DefaultSecurityOptions
            {
                ApplicationToken = ApplicationToken,
                TenantId = "piq-test",
                DevelopmentMode = true,
                EnableDevelopmentConvenience = true,
                // Local identities come from configuration, never from a compiled default (DEC-016).
                Users = new List<DefaultSecurityUser>
                {
                    new()
                    {
                        UserName = "analyst",
                        Password = "piq-test-analyst-password",
                        DisplayName = "Development Analyst",
                        Capabilities = new List<string>
                        {
                            PiqCapabilities.OpportunityRead,
                            PiqCapabilities.ThesisRead,
                            PiqCapabilities.AnalyticsExecute,
                        },
                    },
                },
            }),
            NullLogger<DefaultSecurityProvider>.Instance,
            TimeProvider.System);
}
