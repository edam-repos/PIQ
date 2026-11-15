using PIQ.Domain.Connectors;
using PIQ.Domain.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// The fingerprint is the idempotency contract: the same fact re-delivered is recorded once, and a corrected
/// value — same natural key, different bytes — is a new ingestion event rather than a silent overwrite
/// (PIQ 07 §5.2).
/// </summary>
public sealed class CanonicalFingerprintTests
{
    private static readonly DateOnly EffectiveDate = new(2024, 9, 28);

    [Fact]
    public void Create_IsStableForTheSameFact()
    {
        var first = CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash-a");
        var second = CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash-a");

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
        Assert.Equal(first.ToLowerInvariant(), first);
    }

    [Fact]
    public void Create_ChangesWhenTheValueChangesSoACorrectionIsANewRecord()
    {
        var original = CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash-a");
        var corrected = CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash-b");

        Assert.NotEqual(original, corrected);
    }

    [Fact]
    public void Create_SeparatesProvidersEntityTypesAndEffectiveDates()
    {
        var baseline = CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash");

        Assert.NotEqual(baseline, CanonicalFingerprint.Create("finnhub", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash"));
        Assert.NotEqual(baseline, CanonicalFingerprint.Create("yahoo", "FinancialPeriod", "AAPL|2024-09-28", EffectiveDate, "hash"));
        Assert.NotEqual(
            baseline,
            CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate.AddDays(1), "hash"));
    }

    [Fact]
    public void Create_IsCaseInsensitiveOnTheProvider()
    {
        Assert.Equal(
            CanonicalFingerprint.Create("Yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash"),
            CanonicalFingerprint.Create("yahoo", "TradeBar", "AAPL|2024-09-28", EffectiveDate, "hash"));
    }

    [Fact]
    public void Create_RejectsAnIncompleteIdentity()
    {
        Assert.Throws<ArgumentException>(() => CanonicalFingerprint.Create("", "TradeBar", "AAPL", EffectiveDate));
        Assert.Throws<ArgumentException>(() => CanonicalFingerprint.Create("yahoo", " ", "AAPL", EffectiveDate));
        Assert.Throws<ArgumentException>(() => CanonicalFingerprint.Create("yahoo", "TradeBar", " ", EffectiveDate));
    }

    [Fact]
    public void Create_WithoutAContentHashStillIdentifiesTheSlot()
    {
        var slot = CanonicalFingerprint.Create("yahoo", "NewsItem", "AAPL|2024-09-28|Headline", EffectiveDate);

        Assert.NotEqual(slot, CanonicalFingerprint.Create("yahoo", "NewsItem", "AAPL|2024-09-28|Headline", EffectiveDate, "hash"));
    }
}
