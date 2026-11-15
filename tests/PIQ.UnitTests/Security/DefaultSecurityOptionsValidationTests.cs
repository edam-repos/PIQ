using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PIQ.Infrastructure.Security;

namespace PIQ.UnitTests.Security;

/// <summary>
/// No credential is compiled into the assembly: the gateway token and the local identities must arrive through
/// configuration, and startup must fail loudly when they do not (DEC-016).
/// </summary>
public sealed class DefaultSecurityOptionsValidationTests
{
    private const string SectionName = DefaultSecurityOptions.SectionName;

    [Fact]
    public void ApplicationToken_HasNoCompiledDefault()
    {
        Assert.Equal(string.Empty, new DefaultSecurityOptions().ApplicationToken);
        Assert.Empty(new DefaultSecurityOptions().Users);
    }

    [Fact]
    public void MissingApplicationToken_FailsValidation()
    {
        var exception = Assert.Throws<OptionsValidationException>(
            () => Resolve(new Dictionary<string, string?>
            {
                [$"{SectionName}:TenantId"] = "piq-test",
                [$"{SectionName}:DevelopmentMode"] = "true",
                [$"{SectionName}:EnableDevelopmentConvenience"] = "false",
            }));

        Assert.Contains("ApplicationToken", exception.Message, StringComparison.Ordinal);
        Assert.Contains("PIQ_LOCAL_DEV_APPLICATION_TOKEN", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DevelopmentTokenIssuanceWithoutUsers_FailsValidation()
    {
        var exception = Assert.Throws<OptionsValidationException>(
            () => Resolve(new Dictionary<string, string?>
            {
                [$"{SectionName}:ApplicationToken"] = "token",
                [$"{SectionName}:DevelopmentMode"] = "true",
                [$"{SectionName}:EnableDevelopmentConvenience"] = "true",
            }));

        Assert.Contains("Users", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfiguredTokenAndUsers_Resolve()
    {
        var options = Resolve(new Dictionary<string, string?>
        {
            [$"{SectionName}:ApplicationToken"] = "token",
            [$"{SectionName}:DevelopmentMode"] = "true",
            [$"{SectionName}:EnableDevelopmentConvenience"] = "true",
            [$"{SectionName}:Users:0:UserName"] = "analyst",
            [$"{SectionName}:Users:0:Password"] = "secret",
            [$"{SectionName}:Users:0:Capabilities:0"] = "Opportunity.Read",
        });

        Assert.Equal("token", options.ApplicationToken);
        var user = Assert.Single(options.Users);
        Assert.Equal("analyst", user.UserName);
        Assert.Equal(["Opportunity.Read"], user.Capabilities);
    }

    private static DefaultSecurityOptions Resolve(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        using var provider = new ServiceCollection()
            .AddLogging()
            .AddPiqDefaultSecurity(configuration)
            .BuildServiceProvider();

        return provider.GetRequiredService<IOptions<DefaultSecurityOptions>>().Value;
    }
}
