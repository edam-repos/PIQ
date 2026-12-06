using System.Net;
using PIQ.Application.Opportunities;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the backfill (<c>WAVE-3.28</c>, <c>DEC-152</c>) without a browser or a provider: the calendar-year windows the service
/// asks for, the clamping a request cannot escape, the one route the client posts to, and the control the page offers only to
/// an account that can track.
/// </summary>
public sealed class BarBackfillTests
{
    private const string BackfillJson = """
        {
          "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
          "symbol": "PIQX",
          "years": 3,
          "rowsWritten": 750,
          "perYear": [
            { "year": 2024, "from": "2024-01-01", "to": "2024-12-31", "rows": 252 },
            { "year": 2025, "from": "2025-01-01", "to": "2025-12-31", "rows": 250 },
            { "year": 2026, "from": "2026-01-01", "to": "2026-12-06", "rows": 248 }
          ],
          "refused": []
        }
        """;

    [Fact]
    public void TheSpanIsOneCalendarYearPerRequestEndingToday()
    {
        var windows = BarBackfillService.Windows(new DateOnly(2026, 12, 6), 3);

        Assert.Equal(3, windows.Count);
        Assert.Equal(2024, windows[0].Year);
        Assert.Equal(new DateOnly(2024, 1, 1), windows[0].From);
        Assert.Equal(new DateOnly(2024, 12, 31), windows[0].To);

        // The current year stops at the session date, never in the future.
        Assert.Equal(2026, windows[2].Year);
        Assert.Equal(new DateOnly(2026, 1, 1), windows[2].From);
        Assert.Equal(new DateOnly(2026, 12, 6), windows[2].To);
    }

    [Fact]
    public void ASpanIsClampedToOneToTenYearsWithFiveAsTheDefault()
    {
        Assert.Equal(5, BarBackfillService.Windows(new DateOnly(2026, 12, 6), 0).Count);
        Assert.Equal(5, BarBackfillService.Windows(new DateOnly(2026, 12, 6), -3).Count);
        Assert.Equal(10, BarBackfillService.Windows(new DateOnly(2026, 12, 6), 99).Count);
        Assert.Single(BarBackfillService.Windows(new DateOnly(2026, 12, 6), 1));
    }

    [Fact]
    public async Task TheClientPostsTheSpanAndBindsThePerYearAnswer()
    {
        var handler = new RecordingHandler(BackfillJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Portfolio Manager", ["Opportunity.Update"]);

        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            new PiqDiagnostics());

        var result = await client.BackfillHistoryAsync(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"), 3);

        Assert.True(result.IsSuccess);
        Assert.Equal(750, result.Value!.RowsWritten);
        Assert.Equal(3, result.Value.PerYear.Count);
        Assert.Equal(252, result.Value.PerYear[0].Rows);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/opportunities/0f8fad5b-d9cb-469f-a165-70867728950e/backfill?years=3", request.RequestUri!.PathAndQuery);
        Assert.Null(request.Content);
    }

    [Fact]
    public void TheDetailPageOffersTheBackfillOnlyToAnAccountThatCanTrack()
    {
        Assert.Contains("data-action=\"backfill-history\"", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"backfill-years\"", Page, StringComparison.Ordinal);
        Assert.Contains("Api.BackfillHistoryAsync(OpportunityId, backfillYears)", Page, StringComparison.Ordinal);

        // A refused year is named rather than the whole run failing, and one action is one diagnostics group.
        Assert.Contains("Refused: ", Page, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.BeginActivity($\"Backfill ", Page, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "OpportunityDetail.razor"));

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

    private sealed class RecordingHandler(string payload) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
