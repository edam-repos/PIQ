using System.Reflection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.6</c> (<c>WI-0251</c>, <c>DEC-185</c>): the two plan shapes in one contract, the ladder's allocations summing
/// to 100% and its prices descending, the discount and the absolute price agreeing with the recorded weighted value, a cadence
/// from the named set, a positive count, the statement that the plan is not an order, and the proof that no type in the plan path
/// can reach a broker, an order or a fill.
/// </summary>
/// <remarks>
/// The examples are the sample workbook's own shape: a weighted value of <b>500</b> discounted 20% / 25% / 30% gives
/// <b>400 / 375 / 350</b>, and allocations of 33% / 33% / 34% sum to 100.
/// </remarks>
public sealed class ValuationPlanRulesTests
{
    [Fact]
    public void AThreeRungLadderIsAcceptedAndItsDiscountsAgreeWithTheWeightedValue()
    {
        var validation = ValuationPlanRules.Validate(Ladder(), 500m);

        Assert.True(validation.IsAccepted, validation.Problem);
        Assert.Null(validation.Problem);

        var values = validation.Values!;
        Assert.Equal(ValuationPlanShapes.Tranches, values.Shape);
        Assert.Equal(3, values.Tranches.Count);
        Assert.Equal(100m, values.Tranches.Sum(rung => rung.AllocationPercent));
        Assert.False(values.Tranches[0].Price <= values.Tranches[1].Price);
        Assert.False(values.Tranches[1].Price <= values.Tranches[2].Price);
        Assert.Equal(400m, values.Tranches[0].Price);
        Assert.Equal(375m, values.Tranches[1].Price);
        Assert.Equal(350m, values.Tranches[2].Price);
        Assert.Null(values.InstalmentAmount);
        Assert.Null(values.InstalmentCadence);
        Assert.Null(values.InstalmentCount);
    }

    [Fact]
    public void APlanThatDeploysNinetyPercentIsRefusedNamingTheSum()
    {
        var draft = Ladder() with
        {
            Tranches =
            [
                new(33m, 400m, 20m),
                new(33m, 375m, 25m),
                new(24m, 350m, 30m),
            ],
        };

        var validation = ValuationPlanRules.Validate(draft, 500m);

        Assert.False(validation.IsAccepted);
        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "tranches");
        Assert.Contains("90", refusal.Reason, StringComparison.Ordinal);
        Assert.Contains("100", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void APriceThatIsNotTheWeightedValueLessItsDiscountIsRefusedNamingTheRungAndTheExpectedPrice()
    {
        var draft = Ladder() with
        {
            Tranches =
            [
                new(33m, 401m, 20m),
                new(33m, 375m, 25m),
                new(34m, 350m, 30m),
            ],
        };

        var validation = ValuationPlanRules.Validate(draft, 500m);

        Assert.False(validation.IsAccepted);
        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "tranches[0].price");
        Assert.Contains("400", refusal.Reason, StringComparison.Ordinal);
        Assert.Contains("one fact, not two claims", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void RungsThatDoNotDescendAreRefused()
    {
        // 350, 375, 400 ascends: a ladder that buys more expensively the higher the price is not a ladder.
        var draft = Ladder() with
        {
            Tranches =
            [
                new(33m, 350m, 30m),
                new(33m, 375m, 25m),
                new(34m, 400m, 20m),
            ],
        };

        var validation = ValuationPlanRules.Validate(draft, 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "tranches[1].price" &&
            refusal.Reason.Contains("strictly descending", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 400, 20)]
    [InlineData(-1, 400, 20)]
    [InlineData(101, 400, 20)]
    public void ARungOutsideItsOwnBoundsIsRefusedNamingTheField(double allocation, double price, double discount)
    {
        var draft = Ladder() with
        {
            Tranches = [new((decimal)allocation, (decimal)price, (decimal)discount)],
        };

        var validation = ValuationPlanRules.Validate(draft, 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter is "tranches[0].allocationPercent" or "tranches[0].price" or "tranches[0].discountPercent");
    }

    [Fact]
    public void ADiscountAndAPriceThatDoNotAgreeAreRefusedEvenWhenThePriceIsPositive()
    {
        var draft = Ladder() with
        {
            Tranches =
            [
                new(50m, 100m, 20m),
                new(50m, 90m, 30m),
            ],
        };

        var validation = ValuationPlanRules.Validate(draft, 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "tranches[0].price");
    }

    [Fact]
    public void ALadderCannotBeCheckedAgainstAWeightedValueThatDoesNotExist()
    {
        var validation = ValuationPlanRules.Validate(Ladder(), weightedValue: null);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "weightedValue" &&
            refusal.Reason.Contains("does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public void AnInstalmentScheduleIsAcceptedWithANamedCadenceAndAPositiveCount()
    {
        var validation = ValuationPlanRules.Validate(Instalments(cadence: "quarterly", count: 4), weightedValue: 500m);

        Assert.True(validation.IsAccepted, validation.Problem);

        var values = validation.Values!;
        Assert.Equal(ValuationPlanShapes.Instalments, values.Shape);
        Assert.Empty(values.Tranches);
        Assert.Equal(250m, values.InstalmentAmount);
        Assert.Equal(ValuationPlanCadences.Quarterly, values.InstalmentCadence);
        Assert.Equal(4, values.InstalmentCount);
    }

    [Theory]
    [InlineData("Fortnightly")]
    [InlineData("")]
    public void ACadenceThatIsNotOneOfTheNamedValuesIsRefused(string cadence)
    {
        var validation = ValuationPlanRules.Validate(Instalments(cadence: cadence, count: 4), weightedValue: 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "instalmentCadence");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void ANonPositiveCountIsRefused(int count)
    {
        var validation = ValuationPlanRules.Validate(Instalments(cadence: "Monthly", count: count), weightedValue: 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "instalmentCount");
    }

    [Fact]
    public void AnInstalmentAmountThatIsNotPositiveIsRefused()
    {
        var draft = Instalments(cadence: "Monthly", count: 4) with { InstalmentAmount = 0m };

        var validation = ValuationPlanRules.Validate(draft, weightedValue: 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "instalmentAmount");
    }

    [Theory]
    [InlineData("Ladder")]
    [InlineData("DCA")]
    public void AShapeThatNamesNeitherPlanIsRefused(string shape)
    {
        var validation = ValuationPlanRules.Validate(Instalments(cadence: "Monthly", count: 4) with { Shape = shape }, 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "shape");
    }

    [Fact]
    public void AnAbsentShapeIsRefusedRatherThanGuessed()
    {
        var validation = ValuationPlanRules.Validate(Instalments(cadence: "Monthly", count: 4) with { Shape = null }, 500m);

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "shape");
    }

    [Fact]
    public void TheTwoShapesDoNotMix()
    {
        var ladderWithTerms = Ladder() with { InstalmentAmount = 100m };
        var ladderRefusals = ValuationPlanRules.Validate(ladderWithTerms, 500m);
        Assert.Contains(ladderRefusals.Refusals, refusal => refusal.Parameter == "instalmentAmount");

        var instalmentsWithLadder = Instalments(cadence: "Monthly", count: 4) with { Tranches = Ladder().Tranches };
        var instalmentRefusals = ValuationPlanRules.Validate(instalmentsWithLadder, 500m);
        Assert.Contains(instalmentRefusals.Refusals, refusal => refusal.Parameter == "tranches");
    }

    [Fact]
    public void APlanWithoutAnAssessmentOrAReasonIsRefused()
    {
        var noAssessment = ValuationPlanRules.Validate(Ladder() with { AssessmentId = null }, 500m);
        Assert.Contains(noAssessment.Refusals, refusal => refusal.Parameter == "assessmentId");

        var noReason = ValuationPlanRules.Validate(Ladder() with { Rationale = "  " }, 500m);
        Assert.Contains(noReason.Refusals, refusal => refusal.Parameter == "rationale");
    }

    [Fact]
    public void TheNotAnOrderStatementIsAFieldOfTheRecordAndSaysWhatItMeans()
    {
        // A stored field, not prose around the table: the row and the payload carry the same sentence.
        Assert.Equal(typeof(string), typeof(ValuationExecutionPlan)
            .GetProperty(nameof(ValuationExecutionPlan.NotAnOrderStatement))!.PropertyType);
        Assert.Equal(typeof(string), typeof(ValuationExecutionPlanModel)
            .GetProperty(nameof(ValuationExecutionPlanModel.NotAnOrderStatement))!.PropertyType);

        Assert.Contains("no order", ValuationPlanRules.NotAnOrderStatement, StringComparison.Ordinal);
        Assert.Contains("no position", ValuationPlanRules.NotAnOrderStatement, StringComparison.Ordinal);
        Assert.Contains("no fill", ValuationPlanRules.NotAnOrderStatement, StringComparison.Ordinal);
        Assert.Contains("broker", ValuationPlanRules.NotAnOrderStatement, StringComparison.Ordinal);
    }

    [Fact]
    public void NoTypeOrPropertyInThePlanPathReferencesABrokerAnOrderOrAFill()
    {
        var execution = new[] { "broker", "order", "fill", "position", "quantity", "routing" };

        foreach (var type in new[]
                 {
                     typeof(ValuationExecutionPlan),
                     typeof(ValuationExecutionPlanDraft),
                     typeof(ValuationPlanTranche),
                     typeof(ValuationPlanTrancheDraft),
                     typeof(ValuationPlanValues),
                     typeof(ValuationExecutionPlanModel),
                     typeof(ValuationExecutionPlanRead),
                     typeof(ValuationExecutionPlanService),
                 })
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                // No property is *named* exactly like an execution instruction: `NotAnOrderStatement` is the denial of one.
                Assert.DoesNotContain(property.Name.ToLowerInvariant(), execution);

                // And no property's type is one: nothing here can hold a broker, an order, a fill or a position.
                var types = new[] { property.PropertyType }
                    .Concat(property.PropertyType.IsGenericType
                        ? property.PropertyType.GetGenericArguments()
                        : Array.Empty<Type>());

                foreach (var propertyType in types)
                {
                    Assert.DoesNotContain(execution, word =>
                        propertyType.Name.Contains(word, StringComparison.OrdinalIgnoreCase));
                }
            }
        }
    }

    private static ValuationExecutionPlanDraft Ladder() =>
        new(
            Guid.Parse("2f6f3d7c-1b9a-4f0e-9a1e-3c5d7b9f1a2b"),
            "Tranches",
            [
                new(33m, 400m, 20m),
                new(33m, 375m, 25m),
                new(34m, 350m, 30m),
            ],
            null,
            null,
            null,
            "Three rungs at the workbook's discount tiers.");

    private static ValuationExecutionPlanDraft Instalments(string cadence, int count) =>
        new(
            Guid.Parse("2f6f3d7c-1b9a-4f0e-9a1e-3c5d7b9f1a2b"),
            "Instalments",
            null,
            250m,
            cadence,
            count,
            "Four equal instalments over the year.");
}
