using Microsoft.Extensions.Configuration;
using PIQ.Infrastructure.Configuration;

namespace PIQ.UnitTests.Configuration;

public sealed class EnvironmentPlaceholdersTests
{
    [Fact]
    public void Expand_ReplacesEveryPlaceholderInOneValue()
    {
        var value = "Host=localhost;Username=${PG_USER};Password=${PG_PASSWORD};";

        var expanded = EnvironmentPlaceholders.Expand(
            value,
            name => name switch
            {
                "PG_USER" => "postgres",
                "PG_PASSWORD" => "s3cret",
                _ => null,
            });

        Assert.Equal("Host=localhost;Username=postgres;Password=s3cret;", expanded);
    }

    [Fact]
    public void Expand_LeavesAValueWithoutPlaceholdersUntouched()
    {
        var value = "Server=localhost,1433;Database=PIQ_SystemOfRecord;Trusted_Connection=True;";

        Assert.Same(value, EnvironmentPlaceholders.Expand(value, _ => null));
    }

    [Fact]
    public void Expand_ThrowsWhenTheVariableIsNotSet()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => EnvironmentPlaceholders.Expand("Password=${MISSING_SECRET};", _ => null));

        Assert.Contains("MISSING_SECRET", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Expand_ThrowsOnAnUnterminatedPlaceholder()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => EnvironmentPlaceholders.Expand("Password=${MISSING;", _ => "value"));

        Assert.Contains("Unterminated", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ApplyTo_RewritesOnlyTheKeysThatHoldPlaceholders()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PiqCatalog"] = "Server=localhost,1434;Password=${CATALOG_PASSWORD};",
                ["ConnectionStrings:SqlServerConnection"] = "Server=localhost,1433;Trusted_Connection=True;",
            });

        var applied = EnvironmentPlaceholders.ApplyTo(
            configuration,
            ["ConnectionStrings:PiqCatalog", "ConnectionStrings:SqlServerConnection"],
            name => name == "CATALOG_PASSWORD" ? "from-environment" : null);

        var built = configuration.Build();

        Assert.Equal(1, applied);
        Assert.Equal("Server=localhost,1434;Password=from-environment;", built["ConnectionStrings:PiqCatalog"]);
        Assert.Equal("Server=localhost,1433;Trusted_Connection=True;", built["ConnectionStrings:SqlServerConnection"]);
    }

    [Fact]
    public void ApplyTo_IgnoresKeysThatAreNotConfigured()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection([]);

        var applied = EnvironmentPlaceholders.ApplyTo(configuration, ["ConnectionStrings:Absent"], _ => "value");

        Assert.Equal(0, applied);
        Assert.Null(configuration.Build()["ConnectionStrings:Absent"]);
    }

    [Fact]
    public void TryExpand_ReportsAnUnsetVariableWithoutThrowing()
    {
        var resolved = EnvironmentPlaceholders.TryExpand("${FINNHUB_API_KEY}", out var expanded, _ => null);

        Assert.False(resolved);
        Assert.Equal("${FINNHUB_API_KEY}", expanded);
    }

    [Fact]
    public void ApplyOptionalTo_ClearsAnUnsetProviderKeySoTheConnectorStaysUnconfigured()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ApiKeys:Finnhub"] = "${FINNHUB_API_KEY}",
                ["ApiKeys:Fred"] = "${FRED_API_KEY}",
                ["PIQ:Connectors:Sec:UserAgent"] = "PIQ research ops@example.test",
            });

        var applied = EnvironmentPlaceholders.ApplyOptionalTo(
            configuration,
            ["ApiKeys:Finnhub", "ApiKeys:Fred", "PIQ:Connectors:Sec:UserAgent"],
            name => name == "FINNHUB_API_KEY" ? "resolved-key" : null);

        var built = configuration.Build();

        Assert.Equal(2, applied);
        Assert.Equal("resolved-key", built["ApiKeys:Finnhub"]);

        // Empty, not the literal placeholder: the connector tests IsNullOrWhiteSpace and reports itself as
        // unconfigured, rather than attempting a call with a token that is actually a variable name.
        Assert.Equal(string.Empty, built["ApiKeys:Fred"]);
        Assert.Equal("PIQ research ops@example.test", built["PIQ:Connectors:Sec:UserAgent"]);
    }
}
