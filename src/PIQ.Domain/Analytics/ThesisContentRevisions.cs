using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The digest behind a recorded thesis content revision (WI-0078). Content authorship has to be provable without
/// copying the thesis text into an audit table, so each of the four body sections is reduced to a stable digest and
/// a revision says which of them changed. Pure functions over the aggregate that is about to be stored, so the
/// digest describes what the thesis actually says rather than what a caller claimed it submitted.
/// </summary>
public static class ThesisContentRevisions
{
    /// <summary>Summary recorded for the revision that first gave the thesis a body.</summary>
    public const string CreatedSummary = "created";

    /// <summary>Summary used when a submission reproduces the recorded body exactly.</summary>
    public const string UnchangedSummary = "unchanged";

    /// <summary>Section label for the thesis statement.</summary>
    public const string StatementSection = "statement";

    /// <summary>Section label for the assumption set.</summary>
    public const string AssumptionsSection = "assumptions";

    /// <summary>Section label for the risk set.</summary>
    public const string RisksSection = "risks";

    /// <summary>Section label for the catalyst set.</summary>
    public const string CatalystsSection = "catalysts";

    /// <summary>Every section label, in the order a summary lists them.</summary>
    public static IReadOnlyList<string> Sections { get; } =
        [StatementSection, AssumptionsSection, RisksSection, CatalystsSection];

    /// <summary>
    /// Reduces the body of a thesis to four digests plus the counts a reader needs to interpret them. Ordering is
    /// canonical (statements and names sorted ordinally) so a caller that reorders its list without changing its
    /// meaning does not manufacture a revision.
    /// </summary>
    /// <param name="thesis">Thesis whose stored body is being recorded.</param>
    /// <returns>The digests and counts of the body.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="thesis"/> is null.</exception>
    public static ThesisContentSnapshot Snapshot(InvestmentThesis thesis)
    {
        ArgumentNullException.ThrowIfNull(thesis);

        var assumptions = thesis.Assumptions
            .OrderBy(assumption => assumption.Statement, StringComparer.Ordinal)
            .ThenBy(assumption => assumption.ValidationStatus, StringComparer.Ordinal)
            .Select(assumption => string.Create(
                CultureInfo.InvariantCulture,
                $"{assumption.Statement.Trim()}|{assumption.ValidationStatus}|{assumption.ConfidenceScore}"));

        var risks = thesis.Risks
            .OrderBy(risk => risk.Name, StringComparer.Ordinal)
            .Select(risk => string.Create(
                CultureInfo.InvariantCulture,
                $"{risk.Name.Trim()}|{risk.Severity}|{risk.ProbabilityPercent}"));

        var catalysts = thesis.Catalysts
            .OrderBy(catalyst => catalyst.Name, StringComparer.Ordinal)
            .Select(catalyst => string.Create(
                CultureInfo.InvariantCulture,
                $"{catalyst.Name.Trim()}|{catalyst.ExpectedDate:yyyy-MM-dd}|{catalyst.PotentialImpact}"));

        return new ThesisContentSnapshot(
            Digest(thesis.ThesisStatement.Trim()),
            Digest(string.Join("\n", assumptions)),
            Digest(string.Join("\n", risks)),
            Digest(string.Join("\n", catalysts)),
            thesis.Assumptions.Count,
            thesis.Risks.Count,
            thesis.Catalysts.Count);
    }

    /// <summary>
    /// Says which sections a revision changed, given the previous one. The first revision answers
    /// <see cref="CreatedSummary"/>; a body identical to the previous revision answers
    /// <see cref="UnchangedSummary"/>, and such a submission must not be recorded at all.
    /// </summary>
    /// <param name="previous">The latest recorded revision, or <c>null</c> when there is none.</param>
    /// <param name="current">The body being recorded.</param>
    /// <returns>A comma-separated list of changed sections, <c>created</c>, or <c>unchanged</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="current"/> is null.</exception>
    public static string Summarize(ThesisContentRevision? previous, ThesisContentSnapshot current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (previous is null)
        {
            return CreatedSummary;
        }

        var changed = new List<string>(Sections.Count);

        if (Differs(previous.StatementFingerprint, current.StatementFingerprint))
        {
            changed.Add(StatementSection);
        }

        if (Differs(previous.AssumptionsFingerprint, current.AssumptionsFingerprint))
        {
            changed.Add(AssumptionsSection);
        }

        if (Differs(previous.RisksFingerprint, current.RisksFingerprint))
        {
            changed.Add(RisksSection);
        }

        if (Differs(previous.CatalystsFingerprint, current.CatalystsFingerprint))
        {
            changed.Add(CatalystsSection);
        }

        return changed.Count == 0 ? UnchangedSummary : string.Join(", ", changed);
    }

    /// <summary>Whether a summary means "nothing changed", so no revision should be written.</summary>
    /// <param name="summary">Summary produced by <see cref="Summarize"/>.</param>
    /// <returns><c>true</c> when the submission changed nothing.</returns>
    public static bool IsUnchanged(string? summary) =>
        string.Equals(summary, UnchangedSummary, StringComparison.Ordinal);

    /// <summary>Whether the recorded body differs from a previous revision in this section.</summary>
    /// <param name="previous">Digest recorded on the previous revision.</param>
    /// <param name="current">Digest of the current body.</param>
    /// <returns><c>true</c> when the section changed.</returns>
    public static bool Differs(string? previous, string? current) =>
        !string.Equals(previous, current, StringComparison.Ordinal);

    private static string Digest(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
}

/// <summary>
/// The canonical digest of one stored thesis body, section by section (WI-0078).
/// </summary>
/// <param name="StatementFingerprint">Digest of the thesis statement.</param>
/// <param name="AssumptionsFingerprint">Digest of the assumption set.</param>
/// <param name="RisksFingerprint">Digest of the risk set.</param>
/// <param name="CatalystsFingerprint">Digest of the catalyst set.</param>
/// <param name="AssumptionCount">Assumptions in the body.</param>
/// <param name="RiskCount">Risk factors in the body.</param>
/// <param name="CatalystCount">Catalysts in the body.</param>
public sealed record ThesisContentSnapshot(
    string StatementFingerprint,
    string AssumptionsFingerprint,
    string RisksFingerprint,
    string CatalystsFingerprint,
    int AssumptionCount,
    int RiskCount,
    int CatalystCount);

