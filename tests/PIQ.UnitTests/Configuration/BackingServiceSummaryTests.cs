using PIQ.WebAPI.Configuration;

namespace PIQ.UnitTests.Configuration;

/// <summary>
/// Pins the startup dependency summary (`WAVE-3.4`, `DEC-125`): a deployment names the backing services it is bound to,
/// and a credential can never appear in that line because only two values are ever read.
/// </summary>
public sealed class BackingServiceSummaryTests
{
    [Fact]
    public void TheSqlServerShapeReportsTheHostAndTheDatabase()
    {
        var summary = BackingServiceSummary.Describe(
            "Server=localhost,1435;Database=PIQ_SystemOfRecord;User Id=sa;Password=secret-value;TrustServerCertificate=True;",
            "Server",
            "Database");

        Assert.Equal("localhost,1435/PIQ_SystemOfRecord", summary);
    }

    [Fact]
    public void ThePostgresShapeReportsTheHostAndTheDatabase()
    {
        var summary = BackingServiceSummary.Describe(
            "Host=postgres;Port=5432;Database=piq_digital_memory;Username=postgres;Password=secret-value;",
            "Host",
            "Database");

        Assert.Equal("postgres/piq_digital_memory", summary);
    }

    [Fact]
    public void AValueTheStringDoesNotCarryIsNamedRatherThanGuessed()
    {
        var summary = BackingServiceSummary.Describe("Server=localhost,1435;Password=secret-value;", "Server", "Database");

        Assert.Equal("localhost,1435/?", summary);
    }

    [Fact]
    public void AnAbsentConnectionStringIsNamedAndNoSecretEverLeavesTheMethod()
    {
        Assert.Equal(BackingServiceSummary.NotConfigured, BackingServiceSummary.Describe(null, "Server", "Database"));
        Assert.Equal(BackingServiceSummary.NotConfigured, BackingServiceSummary.Describe("   ", "Host", "Database"));

        // The whole point of the helper: the password in the input is not part of the output, whatever the shape.
        var sql = BackingServiceSummary.Describe("Server=db;Database=d;Password=secret-value;", "Server", "Database");
        var postgres = BackingServiceSummary.Describe("Host=h;Database=d;Password=secret-value;", "Host", "Database");

        Assert.DoesNotContain("secret-value", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-value", postgres, StringComparison.Ordinal);
    }
}
