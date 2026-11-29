using System.Text.RegularExpressions;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the trace level's contract (<c>WAVE-3.20</c>, <c>DEC-145</c>) without a browser: one key (<c>piq-trace</c>) and
/// one module own the preference, it is read before the first trace, the settings modal offers the three exact labels and
/// writes through that one service, the trace happens once at the API boundary and never names a query value, and the
/// navigation and session lines are Verbose-only. Whether the panel renders them is the render check's evidence.
/// </summary>
public sealed class PiqTraceContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string TraceModule => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-trace.js"));

    private static string TraceStorage => File.ReadAllText(Path.Combine(ClientRoot, "Services", "PiqTraceStorage.cs"));

    private static string TracePreference => File.ReadAllText(Path.Combine(ClientRoot, "Services", "PiqTracePreference.cs"));

    private static string Settings => File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqSettingsDialog.razor"));

    private static string Program => File.ReadAllText(Path.Combine(ClientRoot, "Program.cs"));

    private static string ApiClient => File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqApiClient.cs"));

    private static string Layout => File.ReadAllText(Path.Combine(ClientRoot, "Layout", "PiqMainLayout.razor"));

    private static string SessionPersistence => File.ReadAllText(Path.Combine(ClientRoot, "Services", "PiqSessionPersistence.cs"));

    private static string SignIn => File.ReadAllText(Path.Combine(ClientRoot, "Pages", "SignIn.razor"));

    private static string TopBar => File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqTopAppBar.razor"));

    private static string Stylesheet => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

    [Fact]
    public void OneModuleOwnsTheThirdKeyAndTheQuietDefault()
    {
        Assert.Contains("const StorageKey = 'piq-trace';", TraceModule, StringComparison.Ordinal);
        Assert.Contains("const Levels = ['failures', 'workflow', 'verbose'];", TraceModule, StringComparison.Ordinal);
        Assert.Contains("export function get()", TraceModule, StringComparison.Ordinal);
        Assert.Contains("export function set(level)", TraceModule, StringComparison.Ordinal);

        // An absent, refused or unknown value reads as failures: a preference never stops the client from loading.
        Assert.Contains("return 'failures';", TraceModule, StringComparison.Ordinal);
        Assert.Contains("localStorage.getItem(StorageKey)", TraceModule, StringComparison.Ordinal);
        Assert.Contains("localStorage.setItem(StorageKey, value)", TraceModule, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLevelIsReadBeforeTheFirstTraceAndBeforeTheSessionRestore()
    {
        // The service goes through the one module and normalises through the one parser; it never touches localStorage.
        Assert.Contains("public const string StorageKey = \"piq-trace\";", TraceStorage, StringComparison.Ordinal);
        Assert.Contains("./js/piq-trace.js", TraceStorage, StringComparison.Ordinal);
        Assert.Contains("InvokeAsync<string?>(\"get\")", TraceStorage, StringComparison.Ordinal);
        Assert.Contains("InvokeAsync<string?>(\"set\"", TraceStorage, StringComparison.Ordinal);
        Assert.Contains("PiqTraceLevels.Parse", TraceStorage, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage.", TraceStorage, StringComparison.Ordinal);

        Assert.Contains("SetTraceLevel(await storage.ReadAsync()", TracePreference, StringComparison.Ordinal);

        Assert.Contains("AddScoped<PiqTraceStorage>()", Program, StringComparison.Ordinal);

        // Order matters: a Verbose restore must be admitted at the stored level, not at the default it would have had a
        // moment earlier if the preference were read after the session.
        var traceIndex = Program.IndexOf("PiqTracePreference.InitializeAsync(host.Services)", StringComparison.Ordinal);
        var sessionIndex = Program.IndexOf("PiqSessionPersistence.InitializeAsync(host.Services)", StringComparison.Ordinal);
        Assert.True(traceIndex >= 0 && sessionIndex > traceIndex, "The trace level must be applied before the session restore.");
    }

    [Fact]
    public void TheSettingsModalOffersTheThreeExactLabelsAndWritesThroughOneService()
    {
        Assert.Contains("piq-trace-choice", Settings, StringComparison.Ordinal);
        Assert.Contains("PiqTraceLevels.All", Settings, StringComparison.Ordinal);
        Assert.Contains("PiqTraceLevels.Label(level)", Settings, StringComparison.Ordinal);
        Assert.Contains("aria-pressed=", Settings, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.SetTraceLevel(level)", Settings, StringComparison.Ordinal);
        Assert.Contains("TraceStorage.WriteAsync(level)", Settings, StringComparison.Ordinal);
        Assert.Contains("piq-trace", Settings, StringComparison.Ordinal);
        Assert.Contains("display preference, not a", Settings, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", Settings, StringComparison.Ordinal);

        // The exact labels the level carries, from the one naming function.
        var levels = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqTraceLevel.cs"));
        Assert.Contains("\"Failures only\"", levels, StringComparison.Ordinal);
        Assert.Contains("\"Workflow\"", levels, StringComparison.Ordinal);
        Assert.Contains("\"Verbose\"", levels, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTraceHappensOnceAtTheApiBoundaryAndCarriesTheWholeRequestLine()
    {
        // One call site, at the boundary: a read method that traced its own call would double the entries.
        Assert.Single(Regex.Matches(ApiClient, @"_diagnostics\.Trace\(").Select(match => match.Value));
        Assert.DoesNotContain("_diagnostics.Trace(", ApiClient[..ApiClient.IndexOf("private async Task<PiqResult<TResult>> SendAsync", StringComparison.Ordinal)], StringComparison.Ordinal);

        // WAVE-3.23 (DEC-149): the request line carries the method, the path and the query string — the lead asked to see
        // the whole request, query keys and values included. No credential travels in a URI.
        Assert.Contains("request.RequestUri?.PathAndQuery", ApiClient, StringComparison.Ordinal);
        Assert.Contains("RequestLine(request)", ApiClient, StringComparison.Ordinal);

        // The line carries the status and the elapsed time; the whole request line is its own field. A failure carries its
        // elapsed time instead of a second information entry.
        Assert.Contains("answered {status} in {elapsed} ms", ApiClient, StringComparison.Ordinal);
        Assert.Contains("answered {status} in {elapsed} ms with no body", ApiClient, StringComparison.Ordinal);
        Assert.Contains("could not be reached after {ElapsedMilliseconds(started)} ms", ApiClient, StringComparison.Ordinal);

        // The token, the body and the headers are never traced.
        Assert.DoesNotContain("Authorization", ApiClient[ApiClient.IndexOf("private async Task<PiqResult<TResult>> SendAsync", StringComparison.Ordinal)..], StringComparison.Ordinal);
    }

    [Fact]
    public void NavigationAndSessionLinesAreVerboseOnlyAndTheShellLetsGo()
    {
        Assert.Contains("Navigation.LocationChanged += OnLocationChanged", Layout, StringComparison.Ordinal);
        Assert.Contains("Navigation.LocationChanged -= OnLocationChanged", Layout, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.TraceVerbose(\"Navigation\"", Layout, StringComparison.Ordinal);
        Assert.DoesNotContain("Diagnostics.Trace(", Layout, StringComparison.Ordinal);

        Assert.Contains("diagnostics.TraceVerbose(\"Session\"", SessionPersistence, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.TraceVerbose(\"Session\"", SignIn, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.TraceVerbose(\"Session\"", TopBar, StringComparison.Ordinal);

        // Sign-in is traced by its outcome, never by the credentials that were typed.
        var sessionTraceLine = SignIn
            .Split('\n')
            .First(line => line.Contains("Diagnostics.TraceVerbose(\"Session\"", StringComparison.Ordinal));
        Assert.DoesNotContain("password", sessionTraceLine, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("applicationToken", sessionTraceLine, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheTraceChoiceIsStyledLikeTheThemeChoice()
    {
        Assert.Contains(".piq-trace-choice", Stylesheet, StringComparison.Ordinal);
        Assert.Contains(".piq-trace-choice .is-selected", Stylesheet, StringComparison.Ordinal);
    }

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
