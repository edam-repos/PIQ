using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins <c>WI-0267</c>: a payload that names no security is refused at the ingestion boundary instead of being admitted
/// under a placeholder, so no opportunity is minted that no reader could use.
/// </summary>
public sealed class IngestionSymbolGuardTests
{
    [Fact]
    public void APayloadThatNamesNoSecurityIsRefusedWithItsReason()
    {
        var refused = Assert.Throws<ProviderPayloadException>(
            () => CanonicalIngestionService.RequireSymbol(null, null, "yahoo", "chart-v8"));

        Assert.Contains("carries no symbol", refused.Message);
        Assert.Contains("nothing was written", refused.Message);
        Assert.Contains("WI-0267", refused.Message);
    }

    [Fact]
    public void ABlankSymbolIsRefusedAsWellAsAMissingOne()
    {
        Assert.Throws<ProviderPayloadException>(
            () => CanonicalIngestionService.RequireSymbol("   ", "", "sec-edgar", "company-facts"));
    }

    [Theory]
    [InlineData("AAPL", null, "AAPL")]
    [InlineData(null, "MSFT", "MSFT")]
    [InlineData(" aapl ", null, "aapl")]
    public void ARecordedSymbolIsAcceptedAndTrimmed(string? outcomeSymbol, string? responseSymbol, string expected)
    {
        Assert.Equal(expected, CanonicalIngestionService.RequireSymbol(outcomeSymbol, responseSymbol, "yahoo", "chart-v8"));
    }
}
