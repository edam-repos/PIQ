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
}
