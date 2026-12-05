using System.Text.Json;
using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the lifecycle move (<c>WAVE-3.25</c>, <c>DEC-150</c>) without a browser: the target travels as the name the platform
/// speaks, the reason travels with it, the client posts to the transition route through the one boundary, the page offers the
/// control only inside the capability check, and an unexplained move is refused before the call.
/// </summary>
public sealed class ThesisLifecycleUiTests
{
    [Fact]
    public void TheTargetStateTravelsAsTheNameThePlatformSpeaks()
    {
        var json = JsonSerializer.Serialize(
            new ThesisTransitionSubmission(ThesisLifecycleState.Validated, "Evidence supports every assumption."),
            PiqClientJson.Options);

        // A numeric enum would land on a member nobody recorded; the platform serializes names, so the client does too.
        Assert.Contains("\"targetState\":\"Validated\"", json, StringComparison.Ordinal);
        Assert.Contains("\"reason\":\"Evidence supports every assumption.\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void TheClientPostsTheMoveToTheTransitionRoute()
    {
        Assert.Contains("public async Task<PiqResult<RecordedThesis>> TransitionThesisAsync(", ApiClient, StringComparison.Ordinal);
        Assert.Contains("$\"api/thesis/{thesisId}/transitions\"", ApiClient, StringComparison.Ordinal);
        Assert.Contains("new ThesisTransitionSubmission(targetState, reason)", ApiClient, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageOffersTheMoveOnlyInsideTheCapabilityCheck()
    {
        var guard = Page.IndexOf("else if (CanAuthor)", StringComparison.Ordinal);
        var control = Page.IndexOf("data-action=\"transition-thesis\"", StringComparison.Ordinal);
        var readOnly = Page.IndexOf("piq-thesis-transition-readonly", StringComparison.Ordinal);

        Assert.True(guard >= 0, "The lifecycle control must sit behind the capability check.");
        Assert.True(control > guard, "The control must come after the capability check.");
        Assert.True(readOnly > control, "An account without the capability must be told in place of the control.");
        Assert.Contains("Your account cannot make", Page[readOnly..(readOnly + 400)], StringComparison.Ordinal);
        Assert.Contains("Thesis.Modify", Page[readOnly..(readOnly + 400)], StringComparison.Ordinal);

        // The control offers only the states the platform reported, and names the field the reason goes in.
        Assert.Contains("<select id=\"thesis-transition-target\"", Page, StringComparison.Ordinal);
        Assert.Contains("recordedThesis.AvailableTransitions", Page, StringComparison.Ordinal);
        Assert.Contains("id=\"thesis-transition-reason\"", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnexplainedMoveIsRefusedBeforeTheCallAndThePlatformsRefusalIsShown()
    {
        Assert.Contains("Enter the reason", Page, StringComparison.Ordinal);
        Assert.Contains("transitionProblem = answer.ProblemDetail", Page, StringComparison.Ordinal);

        // One action, one diagnostics group.
        Assert.Contains("Diagnostics.BeginActivity(", Page, StringComparison.Ordinal);
        Assert.Contains("Move thesis", Page, StringComparison.Ordinal);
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
