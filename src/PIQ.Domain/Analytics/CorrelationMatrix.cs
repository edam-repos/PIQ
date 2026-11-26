using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One off-diagonal cell of the recorded correlation matrix (<c>WI-0132</c>, <c>DEC-107</c>): the coefficient the
/// platform computed over the sessions both series actually share, and the evidence it was computed from.
/// </summary>
/// <remarks>
/// <para>
/// <b>The pair is aligned by recorded session, not by position in an array.</b> Each series' returns are computed over its
/// own consecutive recorded sessions and the two return series are then intersected on <c>TradingDate</c>, so a session
/// only one of them recorded is absent from the calculation rather than silently shifting the other series by one
/// day. <see cref="SessionsUsed"/> is the number of aligned <em>returns</em>, not of prices.
/// </para>
/// <para>
/// <b>Insufficient overlap is an absence, never zero.</b> A correlation of <c>0</c> says two series are unrelated; a pair
/// the platform cannot test says nothing at all. Below <see cref="CorrelationMatrixCalculator.MinimumCommonReturnSessions"/>
/// the coefficient is <c>null</c> and <see cref="Note"/> names the shortfall.
/// </para>
/// </remarks>
/// <param name="FirstSymbol">Ticker of the first member, lower in ordinal order than the second.</param>
/// <param name="SecondSymbol">Ticker of the second member.</param>
/// <param name="SessionsUsed">Recorded sessions both series share and that carry a return in each.</param>
/// <param name="FirstSession">Oldest common return session, or <c>null</c> when the pair shares none.</param>
/// <param name="LastSession">Newest common return session, or <c>null</c> when the pair shares none.</param>
/// <param name="Coefficient">Pearson coefficient over the aligned returns, four places; <c>null</c> when the pair is absent.</param>
/// <param name="Note">Why the coefficient is absent, or <c>null</c> when it was computed.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the pair and every aligned session with both returns.</param>
public sealed record CorrelationPair(
    string FirstSymbol,
    string SecondSymbol,
    int SessionsUsed,
    DateTime? FirstSession,
    DateTime? LastSession,
    decimal? Coefficient,
    string? Note,
    string EvidenceFingerprint);

/// <summary>
/// The recorded correlation matrix of a named cohort (<c>WI-0132</c>): the members the platform resolved and one entry per
/// pair it could align.
/// </summary>
/// <remarks>
/// Only off-diagonal pairs are produced. A diagonal of <c>1.0</c> is a definition, not a measurement, and a platform that
/// served it as a computed cell would be reporting arithmetic it did not do.
/// </remarks>
/// <param name="Members">Tickers in the cohort, sorted ordinally; the matrix's axes in the order the pairs follow.</param>
/// <param name="Pairs">One entry per pair, ordered by first symbol then second.</param>
/// <param name="MinimumSessions">Aligned returns a pair needs before a coefficient is served.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the members and every pair's evidence.</param>
/// <param name="Note">Why the matrix is empty or short, or <c>null</c> when at least one pair was computed.</param>
public sealed record RecordedCorrelationMatrix(
    IReadOnlyList<string> Members,
    IReadOnlyList<CorrelationPair> Pairs,
    int MinimumSessions,
    string EvidenceFingerprint,
    string? Note);

/// <summary>
/// Computes the recorded correlation matrix over a cohort's recorded daily bars (<c>WI-0132</c>, <c>DEC-107</c>) in one
/// pure function.
/// </summary>
/// <remarks>
/// <para>
/// <b>It is the platform's arithmetic.</b> Correlating two price series in the browser is the arithmetic <c>DEC-035</c>
/// forbids; this function exists so a heatmap draws cells the platform can reproduce from the rows it read, and
/// <c>WI-0103</c> — the recorded correlation the risk surfaces have wanted since <c>WAVE-1.18</c> — becomes a fact rather
/// than a blank panel.
/// </para>
/// <para>
/// <b>Returns, not prices.</b> Correlating closes directly would report two trending series as correlated because both
/// trend. The coefficient is computed over simple daily returns (<c>close_t / close_t-1 - 1</c>) on each series' own
/// consecutive recorded sessions, then aligned by session date.
/// </para>
/// <para>
/// <b>No clock and no storage.</b> The matrix is recomputed on read from the recorded bars and carries a content-derived
/// fingerprint per pair, exactly as the moving average does (<c>DEC-078</c>, <c>DEC-039</c>).
/// </para>
/// </remarks>
public static class CorrelationMatrixCalculator
{
    /// <summary>Aligned returns a pair needs before the platform serves a coefficient.</summary>
    public const int MinimumCommonReturnSessions = 20;

    /// <summary>Decimal places a coefficient is rounded to before it is served.</summary>
    public const int ValueScale = 4;

    /// <summary>Smallest cohort a matrix is computed over.</summary>
    public const int MinimumMembers = 2;

    /// <summary>Largest cohort a matrix is computed over, so the read stays bounded.</summary>
    public const int MaximumMembers = 10;

    /// <summary>Computes every pair the recorded bars of a cohort support.</summary>
    /// <param name="series">Recorded bar series of the cohort, one per opportunity, in any order.</param>
    /// <returns>The sorted members and one pair per combination, with the absent pairs named.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is null.</exception>
    public static RecordedCorrelationMatrix Compute(IReadOnlyList<RecordedBarSeries> series)
    {
        ArgumentNullException.ThrowIfNull(series);

        // One member per ticker: a cohort that names the same recorded series twice would otherwise report a pair of a
        // series with itself as a computed coefficient.
        var members = series
            .GroupBy(candidate => candidate.Symbol, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(candidate => candidate.Symbol, StringComparer.Ordinal)
            .ToArray();

        if (members.Length < MinimumMembers)
        {
            return new RecordedCorrelationMatrix(
                members.Select(member => member.Symbol).ToArray(),
                [],
                MinimumCommonReturnSessions,
                MatrixFingerprint(members.Select(member => member.Symbol).ToArray(), []),
                NotEnoughMembersNote(members.Length));
        }

        var pairs = new List<CorrelationPair>();

        for (var first = 0; first < members.Length - 1; first++)
        {
            for (var second = first + 1; second < members.Length; second++)
            {
                pairs.Add(Pair(members[first], members[second]));
            }
        }

        var computable = pairs.Exists(pair => pair.Coefficient is not null);

        return new RecordedCorrelationMatrix(
            members.Select(member => member.Symbol).ToArray(),
            pairs,
            MinimumCommonReturnSessions,
            MatrixFingerprint(members.Select(member => member.Symbol).ToArray(), pairs),
            computable ? null : NoPairComputableNote(pairs));
    }

    private static string NotEnoughMembersNote(int resolved) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{resolved} recorded series resolved from the cohort, and a correlation matrix needs at least {MinimumMembers}. A matrix of one member would report only its own definition.");

    private static string NoPairComputableNote(IReadOnlyList<CorrelationPair> pairs)
    {
        var best = pairs.Count == 0 ? 0 : pairs.Max(pair => pair.SessionsUsed);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"No pair in this cohort shares {MinimumCommonReturnSessions} recorded sessions that carry a return; the largest overlap is {best}. Below that floor a coefficient would describe the calendar rather than the series, so every pair is absent rather than zero.");
    }

    private static CorrelationPair Pair(RecordedBarSeries first, RecordedBarSeries second)
    {
        var firstReturns = Returns(first);
        var secondReturns = Returns(second);

        var aligned = firstReturns.Keys
            .Intersect(secondReturns.Keys)
            .Order()
            .ToArray();

        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"cr|{first.Symbol}|{second.Symbol}|{aligned.Length};");

        foreach (var session in aligned)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{session:yyyy-MM-dd}|{firstReturns[session].ToString(CultureInfo.InvariantCulture)}|{secondReturns[session].ToString(CultureInfo.InvariantCulture)};");
        }

        var fingerprint = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));

        if (aligned.Length < MinimumCommonReturnSessions)
        {
            return new CorrelationPair(
                first.Symbol,
                second.Symbol,
                aligned.Length,
                aligned.Length == 0 ? null : aligned[0],
                aligned.Length == 0 ? null : aligned[^1],
                null,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{aligned.Length} recorded session(s) carry a return in both series; a coefficient needs at least {MinimumCommonReturnSessions}. The pair is absent rather than zero."),
                fingerprint);
        }

        var coefficient = Pearson(aligned, firstReturns, secondReturns);

        return new CorrelationPair(
            first.Symbol,
            second.Symbol,
            aligned.Length,
            aligned[0],
            aligned[^1],
            coefficient,
            coefficient is null
                ? "One of the two series does not vary over the aligned sessions, so no coefficient is defined."
                : null,
            fingerprint);
    }

    /// <summary>Simple daily returns of one series, keyed by the recorded session the return is realised on.</summary>
    private static Dictionary<DateTime, decimal> Returns(RecordedBarSeries series)
    {
        var returns = new Dictionary<DateTime, decimal>(series.Bars.Count);

        for (var index = 1; index < series.Bars.Count; index++)
        {
            var previous = series.Bars[index - 1].Close;

            if (previous == 0m)
            {
                // A zero recorded close cannot anchor a return: the session contributes nothing rather than an infinity.
                continue;
            }

            returns[series.Bars[index].TradingDate] = (series.Bars[index].Close - previous) / previous;
        }

        return returns;
    }

    private static decimal? Pearson(
        IReadOnlyList<DateTime> sessions,
        Dictionary<DateTime, decimal> first,
        Dictionary<DateTime, decimal> second)
    {
        var count = sessions.Count;
        var sumFirst = 0m;
        var sumSecond = 0m;

        foreach (var session in sessions)
        {
            sumFirst += first[session];
            sumSecond += second[session];
        }

        var meanFirst = sumFirst / count;
        var meanSecond = sumSecond / count;
        var covariance = 0m;
        var varianceFirst = 0m;
        var varianceSecond = 0m;

        foreach (var session in sessions)
        {
            var firstDeviation = first[session] - meanFirst;
            var secondDeviation = second[session] - meanSecond;

            covariance += firstDeviation * secondDeviation;
            varianceFirst += firstDeviation * firstDeviation;
            varianceSecond += secondDeviation * secondDeviation;
        }

        if (varianceFirst == 0m || varianceSecond == 0m)
        {
            return null;
        }

        var denominator = Math.Sqrt((double)(varianceFirst * varianceSecond));

        if (denominator == 0d)
        {
            return null;
        }

        var coefficient = (double)covariance / denominator;

        return Math.Round((decimal)coefficient, ValueScale, MidpointRounding.AwayFromZero);
    }

    private static string MatrixFingerprint(IReadOnlyList<string> members, IReadOnlyList<CorrelationPair> pairs)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"cm|{MinimumCommonReturnSessions}|");

        foreach (var member in members)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{member};");
        }

        foreach (var pair in pairs)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{pair.EvidenceFingerprint}|{pair.Coefficient?.ToString(CultureInfo.InvariantCulture) ?? "-"};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
