using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0021's acceptance criteria: assumptions carry a known validation status, risks carry a known
/// severity, catalysts carry a known impact and an expected date, and a thesis cannot be validated while it is
/// missing the evidence it would be held accountable for.
/// </summary>
public sealed class ThesisInvariantsTests
{
    [Fact]
    public void ACompleteSubmission_HasNoViolations()
    {
        var thesis = new InvestmentThesis
        {
            ThesisStatement = "Accelerated computing demand outruns the market's estimate for two more years.",
            Assumptions =
            [
                new Assumption
                {
                    Statement = "Data-centre revenue grows faster than 20% for four quarters.",
                    ValidationStatus = AssumptionValidationStatus.Validated,
                    ConfidenceScore = 75m,
                    LastEvaluatedDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
                },
            ],
        };

        Assert.Empty(ThesisInvariants.ValidateForValidation(thesis));
    }

    [Fact]
    public void AnUnnamedAssumption_IsRejected()
    {
        var violations = ThesisInvariants.Validate(new Assumption
        {
            Statement = "   ",
            ValidationStatus = AssumptionValidationStatus.Unverified,
            ConfidenceScore = 50m,
        });

        Assert.Contains(violations, violation => violation.Contains("must state", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnknownValidationStatus_IsRejectedWithTheVocabulary()
    {
        var violations = ThesisInvariants.Validate(new Assumption
        {
            Statement = "Margins hold.",
            ValidationStatus = "Probably",
            ConfidenceScore = 50m,
        });

        Assert.Contains(violations, violation => violation.Contains("Challenged", StringComparison.Ordinal));
    }

    [Fact]
    public void AnEvaluatedAssumption_MustRecordWhenItWasEvaluated()
    {
        var violations = ThesisInvariants.Validate(new Assumption
        {
            Statement = "Margins hold.",
            ValidationStatus = AssumptionValidationStatus.Validated,
            ConfidenceScore = 80m,
            LastEvaluatedDate = null,
        });

        Assert.Contains(violations, violation => violation.Contains("last evaluated", StringComparison.Ordinal));
    }

    [Fact]
    public void ARisk_MustBeNamedAndCarryAKnownSeverity()
    {
        var violations = ThesisInvariants.Validate(new RiskFactor
        {
            Name = string.Empty,
            Severity = "Catastrophic",
            ProbabilityPercent = 150m,
        });

        Assert.Equal(3, violations.Count);
        Assert.Contains(violations, violation => violation.Contains("Severe", StringComparison.Ordinal));
        Assert.Contains(violations, violation => violation.Contains("probability", StringComparison.Ordinal));
    }

    [Fact]
    public void ACatalyst_MustCarryAnExpectedDateAndAKnownImpact()
    {
        var violations = ThesisInvariants.Validate(new Catalyst
        {
            Name = "Q4 earnings beat",
            ExpectedDate = null,
            PotentialImpact = "Bullish",
        });

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, violation => violation.Contains("date", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(violations, violation => violation.Contains("Neutral", StringComparison.Ordinal));
    }

    [Fact]
    public void AThesisCannotBeValidatedWithoutAnAssumption()
    {
        var thesis = new InvestmentThesis
        {
            ThesisStatement = "A rationale with nothing testable behind it.",
        };

        var violations = ThesisInvariants.ValidateForValidation(thesis);

        Assert.Contains(violations, violation => violation.Contains("explicit assumption", StringComparison.Ordinal));
    }

    [Fact]
    public void AStatementIsRequired_AndBounded()
    {
        Assert.NotEmpty(ThesisInvariants.ValidateStatement(null));
        Assert.NotEmpty(ThesisInvariants.ValidateStatement("   "));
        Assert.NotEmpty(
            ThesisInvariants.ValidateStatement(
                new string('x', ThesisInvariants.MaxStatementLength + 1)));
        Assert.Empty(ThesisInvariants.ValidateStatement("A rationale the platform can hold accountable."));
    }
}
