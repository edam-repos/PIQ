using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the evidence and expectation writes (<c>WAVE-3.26</c>, <c>DEC-150</c>) without a browser: assumptions carry their
/// evidence through the assumption route, expectations are submitted and resolved through the opportunity routes, each
/// control sits inside the capability check, and the client refuses only what it can know — an evaluation with no date, a
/// blank measure.
/// </summary>
public sealed class ThesisEvidenceAndExpectationsTests
{
    [Fact]
    public void TheEvidenceIsPostedToTheAssumptionRouteWithItsStatusAndDate()
    {
        Assert.Contains("public async Task<PiqResult<RecordedThesis>> RecordAssumptionEvidenceAsync(", ApiClient, StringComparison.Ordinal);
        Assert.Contains("$\"api/thesis/{thesisId}/assumptions/evidence\"", ApiClient, StringComparison.Ordinal);
        Assert.Contains(
            "new ThesisEvidenceSubmission(assumptionId, validationStatus, confidenceScore, evaluatedAt)",
            ApiClient,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AnEvaluationWithNoDateIsRefusedBeforeTheCallOnceTheStatusIsNotUnverified()
    {
        // The platform requires the date; the form says so before spending a call, and still shows the platform's own
        // refusal if the call is made anyway.
        Assert.Contains(
            "The platform requires an evaluation date once the status is no longer Unverified.",
            Page,
            StringComparison.Ordinal);
        Assert.Contains("evidenceProblem = answer.ProblemDetail", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEvidenceControlSitsInsideTheCapabilityCheckAndOnlyOverRecordedAssumptions()
    {
        Assert.Contains("data-role=\"thesis-evidence\"", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"record-evidence\"", Page, StringComparison.Ordinal);
        Assert.Contains("@foreach (var meter in board.Meters)", Page, StringComparison.Ordinal);
        Assert.Contains("piq-thesis-evidence-readonly", Page, StringComparison.Ordinal);

        var guard = Page.IndexOf("<div class=\"piq-thesis-evidence\"", StringComparison.Ordinal);
        var readOnly = Page.IndexOf("piq-thesis-evidence-readonly", StringComparison.Ordinal);
        Assert.True(guard >= 0 && readOnly > guard, "The read-only sentence must sit where the control would be.");
    }

    [Fact]
    public void AnExpectationIsSubmittedWithItsMeasureAndValueThroughTheOpportunityRoute()
    {
        Assert.Contains("public Task<PiqResult<RecordedExpectation>> SubmitExpectationAsync(", ApiClient, StringComparison.Ordinal);
        Assert.Contains("$\"api/opportunities/{opportunityId}/expectations\"", ApiClient, StringComparison.Ordinal);
        Assert.Contains("new ExpectationSubmission(expectationType, expectedValue)", ApiClient, StringComparison.Ordinal);

        Assert.Contains("data-action=\"submit-expectation\"", Page, StringComparison.Ordinal);
        Assert.Contains("id=\"expectation-type\"", Page, StringComparison.Ordinal);
        Assert.Contains("id=\"expectation-value\"", Page, StringComparison.Ordinal);
        Assert.Contains("Enter the measure the expectation is about", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOutcomeIsOfferedOnlyForAnExpectationStillOpen()
    {
        Assert.Contains("public Task<PiqResult<RecordedExpectation>> RecordExpectationOutcomeAsync(", ApiClient, StringComparison.Ordinal);
        Assert.Contains("expectations/{expectationId}/outcome", ApiClient, StringComparison.Ordinal);
        Assert.Contains("new ExpectationOutcome(actualValue)", ApiClient, StringComparison.Ordinal);

        // Only an Open row has an outcome to record; a resolved one is history, and the platform refuses a different value
        // with 409 rather than overwriting it.
        Assert.Contains("string.Equals(expectation.Status, \"Open\", StringComparison.OrdinalIgnoreCase)", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"record-outcome\"", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheExpectationFormsAreGatedAndTheCapabilityIsNamed()
    {
        Assert.Contains("data-role=\"thesis-expectation\"", Page, StringComparison.Ordinal);
        Assert.Contains("piq-thesis-expectation-readonly", Page, StringComparison.Ordinal);
        Assert.Contains("Recording an expectation needs the", Page, StringComparison.Ordinal);
        Assert.Contains("Thesis.Modify", Page, StringComparison.Ordinal);

        // One action, one diagnostics group, for each of the three writes.
        Assert.Contains("Record evidence for ", Page, StringComparison.Ordinal);
        Assert.Contains("Record expectation ", Page, StringComparison.Ordinal);
        Assert.Contains("Record outcome ", Page, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "WorkbenchThesis.razor"));

    private static string ApiClient => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqApiClient.cs"));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PIQ.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
