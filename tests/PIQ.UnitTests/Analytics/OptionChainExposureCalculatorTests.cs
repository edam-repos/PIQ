using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0134</c> and <c>DEC-106</c>: the exposure is the recorded Greek times the recorded open interest, bucketed
/// by the recorded option type with an unclassified bucket rather than a dropped one, an empty chain is a named absence
/// rather than zero exposure, and the result states that no position is recorded.
/// </summary>
public sealed class OptionChainExposureCalculatorTests
{
    [Fact]
    public void CallsAndPutsAreSummedSeparatelyAndWeightedByTheirRecordedOpenInterest()
    {
        var chain = Chain(
            Contract("C1", "Call", openInterest: 10, delta: 0.5m),
            Contract("C2", "call", openInterest: 30, delta: 0.4m),
            Contract("P1", "Put", openInterest: 20, delta: -0.3m, gamma: 0.05m));

        var exposure = OptionChainExposureCalculator.Compute(chain);

        Assert.Equal(3, exposure.ContractsRecorded);
        Assert.Equal(60L, exposure.TotalOpenInterest);

        Assert.Equal(2, exposure.Calls.Contracts);
        Assert.Equal(40L, exposure.Calls.OpenInterest);
        Assert.Equal(17m, exposure.Calls.DeltaExposure);

        Assert.Equal(1, exposure.Puts.Contracts);
        Assert.Equal(20L, exposure.Puts.OpenInterest);
        Assert.Equal(-6m, exposure.Puts.DeltaExposure);
        Assert.Equal(1m, exposure.Puts.GammaExposure);

        Assert.Equal(0, exposure.Unclassified.Contracts);
        Assert.Equal(0L, exposure.Unclassified.OpenInterest);
        Assert.Null(exposure.Note);
    }

    [Fact]
    public void AContractWithARecordedTypeThatIsNeitherCallNorPutIsCountedNotDropped()
    {
        var chain = Chain(
            Contract("C1", "Call", openInterest: 10, delta: 0.5m),
            Contract("X1", "Strangle", openInterest: 5, delta: 0.2m));

        var exposure = OptionChainExposureCalculator.Compute(chain);

        Assert.Equal(15L, exposure.TotalOpenInterest);
        Assert.Equal(1, exposure.Unclassified.Contracts);
        Assert.Equal(5L, exposure.Unclassified.OpenInterest);
        Assert.Equal(1m, exposure.Unclassified.DeltaExposure);
        Assert.Equal(exposure.TotalOpenInterest, exposure.Calls.OpenInterest + exposure.Puts.OpenInterest + exposure.Unclassified.OpenInterest);
    }

    [Fact]
    public void AnEmptyChainIsANamedAbsenceRatherThanZeroExposure()
    {
        var exposure = OptionChainExposureCalculator.Compute(
            new RecordedOptionChain(Guid.NewGuid(), "EMPTY", []));

        Assert.Equal(0, exposure.ContractsRecorded);
        Assert.Equal(0L, exposure.TotalOpenInterest);
        Assert.Equal(OptionChainExposureCalculator.NoContractsNote, exposure.Note);
        Assert.Equal(0, exposure.Calls.Contracts);
        Assert.Equal(0, exposure.Puts.Contracts);
        Assert.Equal(64, exposure.EvidenceFingerprint.Length);
        Assert.Empty(exposure.Expirations);
    }

    [Fact]
    public void AChainWithNoRecordedOpenInterestSaysWhyItsExposureIsZero()
    {
        var chain = Chain(Contract("C1", "Call", openInterest: 0, delta: 0.5m));

        var exposure = OptionChainExposureCalculator.Compute(chain);

        Assert.Equal(1, exposure.ContractsRecorded);
        Assert.Equal(0L, exposure.TotalOpenInterest);
        Assert.Equal(0m, exposure.Calls.DeltaExposure);
        Assert.Equal(OptionChainExposureCalculator.NoOpenInterestNote, exposure.Note);
    }

    [Fact]
    public void TheExposureIsTheRecordedGreekMultipliedByTheRecordedOpenInterest()
    {
        var chain = Chain(Contract("C1", "Call", openInterest: 10, delta: 0.5m, gamma: 0.1m, theta: -0.05m, vega: 0.2m, rho: 0.01m));

        var exposure = OptionChainExposureCalculator.Compute(chain);

        Assert.Equal(5m, exposure.Calls.DeltaExposure);
        Assert.Equal(1m, exposure.Calls.GammaExposure);
        Assert.Equal(-0.5m, exposure.Calls.ThetaExposure);
        Assert.Equal(2m, exposure.Calls.VegaExposure);
        Assert.Equal(0.1m, exposure.Calls.RhoExposure);
    }

    [Fact]
    public void EveryResultStatesThatNoPositionIsRecorded()
    {
        var exposure = OptionChainExposureCalculator.Compute(
            Chain(Contract("C1", "Call", openInterest: 10, delta: 0.5m)));

        Assert.Equal(OptionChainExposureCalculator.ExposureBasis, exposure.Basis);
        Assert.Contains("not a portfolio exposure", exposure.Basis, StringComparison.Ordinal);
        Assert.Contains("No position", exposure.Basis, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFingerprintIgnoresTheOrderTheChainArrivedInAndChangesWithAGreek()
    {
        var first = Contract("C1", "Call", openInterest: 10, delta: 0.5m);
        var second = Contract("C2", "Put", openInterest: 20, delta: -0.2m);

        var forward = OptionChainExposureCalculator.Compute(Chain(first, second));
        var reversed = OptionChainExposureCalculator.Compute(Chain(second, first));

        Assert.Equal(forward.EvidenceFingerprint, reversed.EvidenceFingerprint);

        var changedGreek = Contract("C1", "Call", openInterest: 10, delta: 0.6m);
        var changed = OptionChainExposureCalculator.Compute(Chain(changedGreek, second));

        Assert.NotEqual(forward.EvidenceFingerprint, changed.EvidenceFingerprint);
    }

    [Fact]
    public void TheRecordedExpirationsAreServedOldestFirst()
    {
        var early = new DateTime(2026, 1, 16, 0, 0, 0, DateTimeKind.Utc);
        var late = new DateTime(2026, 6, 19, 0, 0, 0, DateTimeKind.Utc);

        var exposure = OptionChainExposureCalculator.Compute(
            Chain(
                Contract("C1", "Call", 10, 0.5m, expiration: late),
                Contract("C2", "Call", 10, 0.5m, expiration: early)));

        Assert.Equal(new[] { early, late }, exposure.Expirations);
    }

    private static RecordedOptionChain Chain(params OptionContract[] contracts) =>
        new(Guid.NewGuid(), "TEST", contracts);

    private static OptionContract Contract(
        string contractId,
        string optionType,
        long openInterest,
        decimal delta,
        decimal gamma = 0.1m,
        decimal theta = -0.05m,
        decimal vega = 0.2m,
        decimal rho = 0.01m,
        DateTime? expiration = null) =>
        new()
        {
            ContractId = contractId,
            OptionType = optionType,
            Strike = 100m,
            ExpirationDate = expiration ?? new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc),
            Bid = 1m,
            Ask = 1.2m,
            LastPrice = 1.1m,
            Volume = 100,
            OpenInterest = openInterest,
            ImpliedVolatility = 0.25m,
            Delta = delta,
            Gamma = gamma,
            Theta = theta,
            Vega = vega,
            Rho = rho,
        };
}
