using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One recorded opportunity of a risk cohort, with the identity fields the concentration read groups by
/// (<c>WI-0133</c>).
/// </summary>
/// <remarks>
/// The sector is the <em>recorded</em> classification on the canonical identity — the field the ticker-profile
/// ingestion path writes. It is not inferred from a name, a description or a model's opinion
/// (<c>AGENTS.md</c> §4). A member whose recorded sector is blank is grouped as unclassified and says so.
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Sector">Recorded top-level sector, or a blank string when none is recorded.</param>
public sealed record RecordedCohortMember(Guid OpportunityId, string Symbol, string Sector);

/// <summary>
/// One sector's share of a risk cohort (<c>WI-0133</c>): how many recorded members it holds, the weight the platform's
/// stated basis gives them, and whether that weight crosses the caller's limit.
/// </summary>
/// <param name="Sector">Recorded sector name, or <see cref="SectorConcentrationCalculator.UnclassifiedSector"/>.</param>
/// <param name="IsClassified">Whether the sector is a recorded classification rather than the unclassified group.</param>
/// <param name="Members">How many cohort members the sector holds.</param>
/// <param name="Symbols">Their tickers, sorted ordinally, so the slice names what it counted.</param>
/// <param name="WeightPercent">The sector's share of the cohort under the stated weight basis, four places.</param>
/// <param name="ExceedsLimit">Whether <paramref name="WeightPercent"/> is greater than the limit the caller set.</param>
public sealed record SectorConcentrationSlice(
    string Sector,
    bool IsClassified,
    int Members,
    IReadOnlyList<string> Symbols,
    decimal WeightPercent,
    bool ExceedsLimit);

/// <summary>
/// The recorded sector concentration of a named cohort (<c>WI-0133</c>, <c>DEC-106</c>): what the platform could group, on
/// what weight basis, against which limit, and which groups cross it.
/// </summary>
/// <remarks>
/// <para>
/// <b>This is a cohort concentration, not a portfolio concentration.</b> The platform records no position, no quantity and
/// no market value, so there is no portfolio to weight. The weight basis is stated in the result
/// (<see cref="WeightBasis"/>) and is equal weight over the cohort's recorded members; a reader who needs
/// value-weighted concentration needs a position model, which <c>DEC-106</c> records as its own decision.
/// </para>
/// <para>
/// <b>The unclassified group is a concentration too.</b> Members whose recorded sector is blank are grouped and weighted
/// like any other, and they can breach the limit. A sector risk the platform cannot attribute is not a risk it may
/// quietly drop.
/// </para>
/// </remarks>
/// <param name="CohortSize">Recorded members the concentration was computed over.</param>
/// <param name="LimitPercent">The effective limit; a requested value is clamped into the platform's bounds.</param>
/// <param name="WeightBasis">The stated basis of every weight, so the number cannot be read as something it is not.</param>
/// <param name="Sectors">One slice per sector and the unclassified group, heaviest first.</param>
/// <param name="BreachCount">How many groups strictly exceed <paramref name="LimitPercent"/>.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the limit, the members' sectors and the served slices.</param>
/// <param name="Note">Why the concentration is empty, or <c>null</c> when it was computed.</param>
public sealed record RecordedSectorConcentration(
    int CohortSize,
    decimal LimitPercent,
    string WeightBasis,
    IReadOnlyList<SectorConcentrationSlice> Sectors,
    int BreachCount,
    string EvidenceFingerprint,
    string? Note);

/// <summary>
/// Computes recorded sector concentration over a cohort (<c>WI-0133</c>) in one pure function.
/// </summary>
/// <remarks>
/// The platform groups the <em>recorded</em> sectors, weights the groups under a stated equal-weight basis and compares
/// each weight with the caller's limit. The comparison is arithmetic, so it happens on the platform; a screen that
/// compared a share with a threshold itself would be the client-side arithmetic <c>DEC-035</c> forbids.
/// </remarks>
public static class SectorConcentrationCalculator
{
    /// <summary>The limit the platform applies when the caller names none.</summary>
    public const decimal DefaultLimitPercent = 25m;

    /// <summary>Smallest limit the platform serves; a limit of zero would report every group as a breach.</summary>
    public const decimal MinimumLimitPercent = 1m;

    /// <summary>Largest limit the platform serves; above it nothing could breach.</summary>
    public const decimal MaximumLimitPercent = 100m;

    /// <summary>The group that holds members with no recorded sector.</summary>
    public const string UnclassifiedSector = "Unclassified";

    /// <summary>The basis every weight is computed on, stated in the result.</summary>
    public const string EqualWeightBasis =
        "Equal weight over the recorded cohort: no position, quantity or market value is recorded, so each member " +
        "carries 100 / cohort size percent. This is a cohort concentration, not a portfolio concentration.";

    /// <summary>Decimal places a weight is rounded to before it is served.</summary>
    public const int ValueScale = 4;

    /// <summary>Computes the recorded concentration of a cohort against a limit.</summary>
    /// <param name="members">Recorded cohort members; order is irrelevant.</param>
    /// <param name="limitPercent">The limit to test, clamped into <see cref="MinimumLimitPercent"/>…<see cref="MaximumLimitPercent"/>.</param>
    /// <returns>The slices, the effective limit, the breach count and a digest of the inputs and the result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="members"/> is null.</exception>
    public static RecordedSectorConcentration Compute(
        IReadOnlyList<RecordedCohortMember> members,
        decimal limitPercent = DefaultLimitPercent)
    {
        ArgumentNullException.ThrowIfNull(members);

        var limit = Math.Clamp(limitPercent, MinimumLimitPercent, MaximumLimitPercent);

        if (members.Count == 0)
        {
            return new RecordedSectorConcentration(
                0,
                limit,
                EqualWeightBasis,
                [],
                0,
                Fingerprint(limit, members, []),
                "No recorded opportunity resolved from the cohort, so no sector has a weight. A concentration over an empty cohort is an absence, not zero percent.");        }

        var slices = members
            .GroupBy(Classify, StringComparer.Ordinal)
            .Select(group => new SectorConcentrationSlice(
                group.Key,
                !string.Equals(group.Key, UnclassifiedSector, StringComparison.Ordinal),
                group.Count(),
                group.Select(member => member.Symbol)
                    .OrderBy(symbol => symbol, StringComparer.Ordinal)
                    .ToArray(),
                Math.Round(
                    group.Count() * 100m / members.Count,
                    ValueScale,
                    MidpointRounding.AwayFromZero),
                group.Count() * 100m / members.Count > limit))
            .OrderByDescending(slice => slice.WeightPercent)
            .ThenBy(slice => slice.Sector, StringComparer.Ordinal)
            .ToArray();

        return new RecordedSectorConcentration(
            members.Count,
            limit,
            EqualWeightBasis,
            slices,
            slices.Count(slice => slice.ExceedsLimit),
            Fingerprint(limit, members, slices),
            null);
    }

    private static string Classify(RecordedCohortMember member) =>
        string.IsNullOrWhiteSpace(member.Sector) ? UnclassifiedSector : member.Sector.Trim();

    private static string Fingerprint(
        decimal limit,
        IReadOnlyList<RecordedCohortMember> members,
        IReadOnlyList<SectorConcentrationSlice> slices)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"sc|{limit}|");

        foreach (var member in members.OrderBy(member => member.Symbol, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture, $"{member.Symbol}|{Classify(member)};");
        }

        foreach (var slice in slices)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{slice.Sector}|{slice.Members}|{slice.WeightPercent.ToString(CultureInfo.InvariantCulture)}|{(slice.ExceedsLimit ? 1 : 0)};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
