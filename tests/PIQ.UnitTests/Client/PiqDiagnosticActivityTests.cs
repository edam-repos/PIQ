using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the activity grouping (<c>WAVE-3.22</c>, <c>DEC-147</c>) without a browser: a scope stamps the entries recorded
/// while it is open, it closes with the action's counts and duration even when the action failed, nesting stamps the
/// innermost action, and grouping never changes what the level admits or what the counters measure.
/// </summary>
public sealed class PiqDiagnosticActivityTests
{
    [Fact]
    public void EntriesRecordedDuringAnActionCarryItsIdentifierAndLaterOnesDoNot()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        using (var activity = diagnostics.BeginActivity("Archive PIQX"))
        {
            diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "POST answered 200 in 41 ms", request: "POST /api/opportunities/x/archive");
            diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET answered 200 in 12 ms", request: "GET /api/opportunities?skip=0&take=50");

            Assert.Equal(activity.ActivityId, diagnostics.Entries[0].ActivityId);
            Assert.Equal(activity.ActivityId, diagnostics.Entries[1].ActivityId);
        }

        Assert.Null(diagnostics.CurrentActivity);

        diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET answered 200 in 9 ms", request: "GET /api/security/me");
        Assert.Null(diagnostics.Entries[0].ActivityId);
    }

    [Fact]
    public void TheActivityClosesWithItsCallCountItsDurationAndWhetherItFailed()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var scope = diagnostics.BeginActivity("  Archive PIQX  ");
        var activityId = scope.ActivityId;
        scope.Dispose();

        var activity = diagnostics.FindActivity(activityId);

        Assert.NotNull(activity);
        Assert.Equal("Archive PIQX", activity!.Label);
        Assert.True(activity.IsComplete);
        Assert.False(activity.Failed);
        Assert.True(activity.Duration >= TimeSpan.Zero);

        // A failed action records its refusal inside the group, and the group says so.
        using (diagnostics.BeginActivity("Archive PIQX"))
        {
            diagnostics.Report(PiqDiagnosticSeverity.Warning, "API", "POST answered 403 in 12 ms", "Forbidden", "/api/opportunities/x/archive");
            diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET answered 200 in 12 ms", request: "GET /api/opportunities?skip=0&take=50");
        }

        var failed = diagnostics.Activities[0];
        Assert.Equal("Archive PIQX", failed.Label);
        Assert.Equal(2, failed.EntryCount);
        Assert.Equal(1, failed.IssueCount);
        Assert.True(failed.Failed);
    }

    [Fact]
    public void ANestedScopeStampsTheInnermostActionAndTheOuterOneResumes()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        using var outer = diagnostics.BeginActivity("Open the workbench");
        diagnostics.Trace("API", "GET answered 200 in 10 ms", request: "GET /api/opportunities?skip=0&take=50");

        var outerEntry = diagnostics.Entries[0];
        Assert.Equal(outer.ActivityId, outerEntry.ActivityId);

        using (var inner = diagnostics.BeginActivity("Load the thesis"))
        {
            diagnostics.Trace("API", "GET answered 200 in 20 ms", request: "GET /api/thesis/x");
            Assert.Equal(inner.ActivityId, diagnostics.Entries[0].ActivityId);
        }

        diagnostics.Trace("API", "GET answered 200 in 30 ms", request: "GET /api/opportunities?skip=0&take=50");

        var entries = diagnostics.Entries;
        Assert.Equal("GET /api/opportunities?skip=0&take=50", entries[2].Request);
        Assert.Equal(outer.ActivityId, entries[2].ActivityId);
        Assert.Equal("GET /api/opportunities?skip=0&take=50", entries[0].Request);
        Assert.Equal(outer.ActivityId, entries[0].ActivityId);
    }

    [Fact]
    public void ADisposedScopeClosesItsActivityOnce()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var scope = diagnostics.BeginActivity("Archive PIQX");
        diagnostics.Trace("API", "POST answered 200 in 41 ms", request: "POST /api/opportunities/x/archive");

        scope.Dispose();
        scope.Dispose();

        var activity = Assert.Single(diagnostics.Activities);
        Assert.Equal(1, activity.EntryCount);
        Assert.True(activity.IsComplete);
    }

    [Fact]
    public void TheQuietDefaultRecordsNothingInsideAnActionEither()
    {
        var diagnostics = new PiqDiagnostics();

        using (diagnostics.BeginActivity("Archive PIQX"))
        {
            Assert.Null(diagnostics.Trace("API", "POST answered 200 in 41 ms", request: "POST /api/opportunities/x/archive"));
        }

        Assert.Empty(diagnostics.Entries);
        Assert.Equal(0, Assert.Single(diagnostics.Activities).EntryCount);
        Assert.False(diagnostics.HasIssues);
    }

    [Fact]
    public void ClearingTheSinkForgetsTheActionsToo()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        string activityId;
        using (var activity = diagnostics.BeginActivity("Track MSFT"))
        {
            activityId = activity.ActivityId;
            diagnostics.Trace("API", "POST answered 201 in 60 ms", request: "GET /api/opportunities?skip=0&take=50");
        }

        Assert.NotNull(diagnostics.FindActivity(activityId));

        diagnostics.Clear();

        Assert.Empty(diagnostics.Activities);
        Assert.Null(diagnostics.FindActivity(activityId));
        Assert.Empty(diagnostics.Entries);
    }
}
