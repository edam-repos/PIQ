using PIQ.Application.Analytics;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// Parses the cohort a risk or model read is computed over (<c>WI-0132</c>, <c>WI-0142</c>): a comma-separated list of two
/// to ten distinct opportunity identifiers, validated by the same rule everywhere so two routes cannot disagree about
/// what a cohort is.
/// </summary>
internal static class CohortQuery
{
    /// <summary>Parses and validates the comma-separated identifiers.</summary>
    /// <param name="ids">Raw query value.</param>
    /// <param name="cohort">The deduplicated identifiers, when the cohort is valid.</param>
    /// <param name="reason">Why the cohort was refused, when it was.</param>
    /// <returns>Whether the cohort can be read.</returns>
    public static bool TryParse(string? ids, out IReadOnlyList<Guid> cohort, out string? reason)
    {
        cohort = [];

        if (string.IsNullOrWhiteSpace(ids))
        {
            reason = "Name the cohort with ids=<guid>,<guid>…; a cohort of at least two recorded opportunities is required.";
            return false;
        }

        var parsed = new List<Guid>();

        foreach (var token in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Guid.TryParse(token, out var id))
            {
                reason = $"'{token}' is not an opportunity identifier.";
                return false;
            }

            parsed.Add(id);
        }

        var validation = RiskCohort.Validate(parsed);

        if (!validation.IsValid)
        {
            reason = validation.Reason;
            return false;
        }

        cohort = validation.OpportunityIds;
        reason = null;
        return true;
    }

    /// <summary>Builds the <c>400</c> a refused cohort is answered with.</summary>
    /// <param name="reason">Why the cohort was refused.</param>
    /// <returns>The validation problem.</returns>
    public static IResult Problem(string reason) =>
        Results.ValidationProblem(
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["ids"] = [reason],
            });
}
