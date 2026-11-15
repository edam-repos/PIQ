using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The invariants of a living thesis (WI-0021), enforced in one place so the API, the lifecycle service and
/// any future agent cannot each invent their own rules: an assumption carries a known validation status and a
/// confidence the platform can score; a risk carries a known severity; a catalyst carries a known expected
/// impact and the date it is expected. Ingestion creates an empty thesis row, so these are rules for a
/// <em>submission</em>, not for every stored row.
/// </summary>
public static class ThesisInvariants
{
    /// <summary>Longest accepted thesis statement, matching the platform's long-text column.</summary>
    public const int MaxStatementLength = 8000;

    /// <summary>Longest accepted assumption statement.</summary>
    public const int MaxAssumptionStatementLength = 2000;

    /// <summary>Validates an assumption submission.</summary>
    /// <param name="assumption">Assumption to validate.</param>
    /// <returns>Violations; empty when the assumption is valid.</returns>
    public static IReadOnlyList<string> Validate(Assumption assumption)
    {
        ArgumentNullException.ThrowIfNull(assumption);

        var violations = new List<string>();

        if (string.IsNullOrWhiteSpace(assumption.Statement))
        {
            violations.Add("An assumption must state what is being assumed.");
        }
        else if (assumption.Statement.Length > MaxAssumptionStatementLength)
        {
            violations.Add($"An assumption statement may not exceed {MaxAssumptionStatementLength} characters.");
        }

        if (!AssumptionValidationStatus.IsKnown(assumption.ValidationStatus))
        {
            violations.Add(
                $"Assumption validation status '{assumption.ValidationStatus}' is not one of: " +
                string.Join(", ", AssumptionValidationStatus.All) + ".");
        }

        if (assumption.ConfidenceScore is < 0m or > 100m)
        {
            violations.Add("Assumption confidence must be between 0 and 100.");
        }

        if (!string.Equals(assumption.ValidationStatus, AssumptionValidationStatus.Unverified, StringComparison.Ordinal)
            && assumption.LastEvaluatedDate is null)
        {
            violations.Add("An assumption that has been evaluated must record when it was last evaluated.");
        }

        return violations;
    }

    /// <summary>Validates a risk-factor submission.</summary>
    /// <param name="risk">Risk factor to validate.</param>
    /// <returns>Violations; empty when the risk is valid.</returns>
    public static IReadOnlyList<string> Validate(RiskFactor risk)
    {
        ArgumentNullException.ThrowIfNull(risk);

        var violations = new List<string>();

        if (string.IsNullOrWhiteSpace(risk.Name))
        {
            violations.Add("A risk factor must be named.");
        }

        if (!RiskSeverity.IsKnown(risk.Severity))
        {
            violations.Add(
                $"Risk severity '{risk.Severity}' is not one of: " + string.Join(", ", RiskSeverity.All) + ".");
        }

        if (risk.ProbabilityPercent is < 0m or > 100m)
        {
            violations.Add("Risk probability must be between 0 and 100.");
        }

        return violations;
    }

    /// <summary>Validates a catalyst submission.</summary>
    /// <param name="catalyst">Catalyst to validate.</param>
    /// <returns>Violations; empty when the catalyst is valid.</returns>
    public static IReadOnlyList<string> Validate(Catalyst catalyst)
    {
        ArgumentNullException.ThrowIfNull(catalyst);

        var violations = new List<string>();

        if (string.IsNullOrWhiteSpace(catalyst.Name))
        {
            violations.Add("A catalyst must be named.");
        }

        if (!CatalystImpact.IsKnown(catalyst.PotentialImpact))
        {
            violations.Add(
                $"Catalyst impact '{catalyst.PotentialImpact}' is not one of: " +
                string.Join(", ", CatalystImpact.All) + ".");
        }

        if (catalyst.ExpectedDate is null)
        {
            violations.Add("A catalyst must carry the date it is expected.");
        }

        return violations;
    }

    /// <summary>
    /// Validates a thesis statement submission.
    /// </summary>
    /// <param name="thesisStatement">Proposed statement.</param>
    /// <returns>Violations; empty when the statement is acceptable.</returns>
    public static IReadOnlyList<string> ValidateStatement(string? thesisStatement)
    {
        var violations = new List<string>();

        if (string.IsNullOrWhiteSpace(thesisStatement))
        {
            violations.Add("A thesis must state the investment rationale.");
            return violations;
        }

        if (thesisStatement.Length > MaxStatementLength)
        {
            violations.Add($"A thesis statement may not exceed {MaxStatementLength} characters.");
        }

        return violations;
    }

    /// <summary>
    /// Validates that a thesis may enter <see cref="ThesisLifecycleState.Validated"/>: a rationale exists and
    /// at least one explicit assumption can be held accountable. A thesis nobody can evaluate is not validated,
    /// it is merely stored.
    /// </summary>
    /// <param name="thesis">Thesis under consideration.</param>
    /// <returns>Violations; empty when the thesis may be validated.</returns>
    public static IReadOnlyList<string> ValidateForValidation(InvestmentThesis thesis)
    {
        ArgumentNullException.ThrowIfNull(thesis);

        var violations = ValidateStatement(thesis.ThesisStatement).ToList();

        if (thesis.Assumptions.Count == 0)
        {
            violations.Add("A thesis cannot be validated without at least one explicit assumption.");
        }

        foreach (var assumption in thesis.Assumptions)
        {
            violations.AddRange(Validate(assumption));
        }

        return violations;
    }
}
