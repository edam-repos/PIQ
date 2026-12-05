using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the thesis authoring path (<c>WAVE-3.24</c>, <c>DEC-150</c>) without a browser: the submission is built from the
/// thesis as recorded so its children travel through unchanged, an opportunity with no thesis posts no children, the page
/// gates the form on <c>Thesis.Modify</c> and names it otherwise, and the client posts the whole document through the one
/// API boundary.
/// </summary>
public sealed class ThesisAuthoringTests
{
    private static readonly Guid OpportunityId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
    private static readonly Guid AssumptionId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");

    [Fact]
    public void TheSubmissionCarriesTheRecordedChildrenThrough()
    {
        var recorded = RecordedThesis();

        var submission = ThesisSubmission.From(recorded, "  A new statement.  ", 42m, 61m);

        Assert.Equal(OpportunityId, submission.OpportunityId);
        Assert.Equal("  A new statement.  ", submission.ThesisStatement);
        Assert.Equal(42m, submission.ConfidenceScore);
        Assert.Equal(61m, submission.PredictabilityScore);

        // The children travel with their identifiers, statuses and dates: the route replaces the document, so dropping them
        // would delete a recorded assumption.
        var assumption = Assert.Single(submission.Assumptions!);
        Assert.Equal(AssumptionId, assumption.AssumptionId);
        Assert.Equal("Renewal rates hold above 90%.", assumption.Statement);
        Assert.Equal("Validated", assumption.ValidationStatus);
        Assert.Equal(78m, assumption.ConfidenceScore);
        Assert.Equal(new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc), assumption.LastEvaluatedDate);

        var risk = Assert.Single(submission.Risks!);
        Assert.Equal("Churn", risk.Name);
        Assert.Equal("High", risk.Severity);
        Assert.Equal(30m, risk.ProbabilityPercent);

        var catalyst = Assert.Single(submission.Catalysts!);
        Assert.Equal("Q4 earnings", catalyst.Name);
        Assert.Equal("Positive", catalyst.PotentialImpact);
        Assert.Equal(new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc), catalyst.ExpectedDate);
    }

    [Fact]
    public void DraftingForAnOpportunityWithNoThesisSendsNoChildren()
    {
        var submission = ThesisSubmission.Draft(OpportunityId, "First statement.", 40m, 55m);

        Assert.Equal(OpportunityId, submission.OpportunityId);
        Assert.Equal("First statement.", submission.ThesisStatement);
        Assert.Empty(submission.Assumptions!);
        Assert.Empty(submission.Risks!);
        Assert.Empty(submission.Catalysts!);
    }

    [Fact]
    public void ThePageGatesTheEditorOnThesisModifyAndNamesTheCapability()
    {
        Assert.Contains("Session.Credentials.Can(PiqClientCapabilities.ThesisModify)", Page, StringComparison.Ordinal);
        Assert.Contains("private bool CanAuthor =>", Page, StringComparison.Ordinal);
        Assert.Contains("data-role=\"thesis-editor\"", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"save-thesis\"", Page, StringComparison.Ordinal);
        Assert.Contains("piq-thesis-readonly", Page, StringComparison.Ordinal);
        Assert.Contains("<code>Thesis.Modify</code>", Page, StringComparison.Ordinal);
        Assert.Equal("Thesis.Modify", PiqClientCapabilities.ThesisModify);
    }

    [Fact]
    public void TheEditorIsRenderedForAnOpportunityWithNoRecordedThesis()
    {
        // The route creates a thesis when the opportunity has none, so the form must sit after both the read and the
        // absence branches — and the no-thesis path builds a draft with no children.
        var absent = Page.IndexOf("The living thesis could not be read.", StringComparison.Ordinal);
        var editor = Page.IndexOf("data-role=\"thesis-editor\"", StringComparison.Ordinal);
        var draft = Page.IndexOf("ThesisSubmission.Draft(", StringComparison.Ordinal);

        Assert.True(absent >= 0 && editor > absent, "The editor must render when no thesis is recorded.");
        Assert.True(draft >= 0, "The no-thesis save path must build a draft.");
        Assert.Contains("Enter the thesis statement", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheClientPostsTheWholeThesisThroughTheOneBoundary()
    {
        Assert.Contains("public async Task<PiqResult<RecordedThesis>> SaveThesisAsync(", ApiClient, StringComparison.Ordinal);
        Assert.Contains("new HttpRequestMessage(HttpMethod.Post, \"api/thesis\")", ApiClient, StringComparison.Ordinal);
        Assert.Contains("JsonContent.Create(submission, options: PiqClientJson.Options)", ApiClient, StringComparison.Ordinal);
        Assert.Contains("request: RequestLine(request)", ApiClient, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "WorkbenchThesis.razor"));

    private static string ApiClient => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqApiClient.cs"));

    private static RecordedThesis RecordedThesis() => new(
        Guid.NewGuid(),
        OpportunityId,
        "Recurring revenue compounds faster than the sector.",
        70m,
        60m,
        49m,
        ThesisLifecycleState.Monitored,
        [ThesisLifecycleState.Retired],
        false,
        null,
        [
            new RecordedAssumption(
                AssumptionId,
                "Renewal rates hold above 90%.",
                "Validated",
                78m,
                new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc)),
        ],
        [new RecordedRisk("Churn", "A large account leaves.", "High", 30m, "Watch the renewal calendar.")],
        [
            new RecordedCatalyst(
                "Q4 earnings",
                "The Q4 print confirms the margin guide.",
                new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                "Positive"),
        ],
        null,
        []);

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
