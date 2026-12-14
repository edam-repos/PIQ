using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.5</c> (<c>WI-0249</c>, <c>DEC-184</c>) against the real system of record: the assessment route computes the
/// spectrum from an authored set and records one immutable row, the read serves that row with the set version it used, a second
/// run records a second row with the same evidence fingerprint rather than rewriting the first, an opportunity with no authored
/// set is refused with the reason instead of being given a fabricated assessment, and the write touches nothing but its own table.
/// </summary>
/// <remarks>
/// The seeded statements make every figure checkable: revenue 800, net income 400, free cash flow 200, dividends 2.00 and ten
/// derived shares over four consecutive quarters, with a balance sheet of 5 000 assets and 3 000 liabilities. The authored set
/// names three P/E peers (18, 22.5, 31.25, so the median is 22.5), weights the methods 0.4/0.4/0.2 and grows the dividend 2%, so
/// the base case is <c>0.4 × 900 + 0.4 × 316.5382 + 0.2 × 25.50 = 491.7153</c> per share and the floor is 200.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class ValuationAssessmentRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static readonly DateTime PeerDate = new(2026, 11, 30);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public ValuationAssessmentRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheAssessmentIsComputedFromTheAuthoredSetAndRecorded()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            var setId = await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();

            var response = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assessment",
                new { rationale = "The first recorded spectrum, from the FY2026 model." });

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, $"{(int)response.StatusCode}: {body}");

            var assessment = JsonSerializer.Deserialize<ValuationAssessmentModel>(body, Options)!;

            Assert.Equal(opportunityId, assessment.OpportunityId);
            Assert.Equal(setId, assessment.AssumptionSetId);
            Assert.Equal(1, assessment.AssumptionSetVersion);
            Assert.Equal(64, assessment.AssumptionSetFingerprint.Length);
            Assert.Equal(64, assessment.EvidenceFingerprint.Length);
            Assert.Equal("Development Analyst", assessment.Author);
            Assert.Equal("The first recorded spectrum, from the FY2026 model.", assessment.Rationale);
            Assert.True(assessment.IsAssessable);

            // The hand-computed base case: 0.4 × 900 (400 of net income at the 22.5 P/E median, over ten shares)
            // + 0.4 × 316.5382 (the projected cash flow, WAVE-4.4's own number on this record) + 0.2 × 25.50 (2.00 grown at
            // 2% over 8%) = 491.7153.
            Assert.Equal(491.7153m, assessment.BaseComposite);
            Assert.Equal(3, assessment.BaseMethodCount);

            // Three scenarios composed, so the weighted value is a mean over all three and the mass is one.
            Assert.Equal(3, assessment.ScenarioCount);
            Assert.Equal(1m, assessment.ProbabilityMass);
            Assert.Equal(
                Math.Round(
                    (0.25m * assessment.BearComposite!.Value)
                    + (0.5m * assessment.BaseComposite!.Value)
                    + (0.25m * assessment.BullComposite!.Value),
                    4,
                    MidpointRounding.AwayFromZero),
                assessment.WeightedValue);

            Assert.NotNull(assessment.RangeLow);
            Assert.NotNull(assessment.RangeHigh);
            Assert.True(assessment.RangeLow <= assessment.RangeHigh);
            Assert.True(assessment.WeightedValue >= assessment.RangeLow);
            Assert.True(assessment.WeightedValue <= assessment.RangeHigh);
            Assert.NotNull(assessment.Dispersion);

            // The floor is beside the spectrum: (5 000 − 3 000 − 0 − 0) over ten shares.
            Assert.Equal(200m, assessment.FloorPerShare);

            // The per-method detail is recorded, one row per method per scenario, and the floor is in it with no weight.
            Assert.Equal(3, assessment.Scenarios.Count);

            var baseScenario = Assert.Single(assessment.Scenarios, scenario => scenario.Kind == ValuationScenarioKind.Base);
            Assert.Equal(3, baseScenario.MethodCount);
            Assert.Equal(1m, baseScenario.WeightedShare);
            Assert.Equal(4, baseScenario.Methods.Count);

            var peers = Assert.Single(baseScenario.Methods, method => method.Method == ValuationMethods.PeerMultiples);
            Assert.Equal(900m, peers.PerShareValue);
            Assert.Equal(0.4m, peers.Weight);
            Assert.StartsWith(PeerMeasures.PriceToEarnings, peers.Label, StringComparison.Ordinal);

            var floor = Assert.Single(baseScenario.Methods, method => method.Method == ValuationMethods.AssetBased);
            Assert.Equal(200m, floor.PerShareValue);
            Assert.Equal(0m, floor.Weight);
            Assert.False(floor.CountsInComposite);

            // The read serves the recorded row, with the set version it used.
            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            Assert.NotNull(read);
            Assert.Null(read!.Absence);
            Assert.Equal(symbol, read.Symbol);
            Assert.Equal(assessment.AssessmentId, read.Assessment!.AssessmentId);
            Assert.Equal(1, read.Assessment.AssumptionSetVersion);
            Assert.Equal(assessment.EvidenceFingerprint, read.Assessment.EvidenceFingerprint);
            Assert.Equal(assessment.BaseComposite, read.Assessment.BaseComposite);
            Assert.Equal(3, read.Assessment.Scenarios.Count);
            Assert.Contains("recommends nothing", read.Note, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASecondRunRecordsASecondRowWithTheSameFingerprintAndTheReadServesTheLatest()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();

            var first = await RecordAsync(client, opportunityId, "The first run.");
            var second = await RecordAsync(client, opportunityId, "The same inputs, run again.");

            // A re-run is a second row, never an edit: the first value stays readable and reproducible.
            Assert.NotEqual(first.AssessmentId, second.AssessmentId);
            Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
            Assert.Equal(first.BaseComposite, second.BaseComposite);

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            Assert.Equal(second.AssessmentId, read!.Assessment!.AssessmentId);
            Assert.Equal("The same inputs, run again.", read.Assessment.Rationale);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            var rows = await db.ValuationAssessments
                .AsNoTracking()
                .Where(assessment => assessment.OpportunityId == opportunityId)
                .CountAsync();

            Assert.Equal(2, rows);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnOpportunityWithNoAuthoredSetIsRefusedWithTheReasonRatherThanGivenAnAssessment()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);

            using var client = await AnalystAsync();

            var response = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assessment",
                new { rationale = "Should never be recorded." });

            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("No authored assumption set", body, StringComparison.Ordinal);

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            // Nothing was recorded, and the read names the absence instead of serving a default.
            Assert.Null(read!.Assessment);
            Assert.NotNull(read.Absence);
            Assert.Contains("No assessment is recorded", read.Absence, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheRationaleIsRequiredAndTheRoutesAreGuarded()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var analyst = await AnalystAsync();

            var refused = await analyst.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assessment",
                new { rationale = "   " });

            var body = await refused.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Contains("rationale", body, StringComparison.Ordinal);

            // An unknown identifier is a 404 on both routes, not an empty answer.
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await analyst.PostAsJsonAsync(
                    $"/api/opportunities/{Guid.NewGuid()}/valuation/assessment",
                    new { rationale = "Unknown ticker." })).StatusCode);

            Assert.Equal(
                HttpStatusCode.NotFound,
                (await analyst.GetAsync($"/api/opportunities/{Guid.NewGuid()}/valuation")).StatusCode);

            // No credential, no route: the assessment is a record, and the read is an opportunity read.
            using var anonymous = _factory.CreateClient();

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                (await anonymous.PostAsJsonAsync(
                    $"/api/opportunities/{opportunityId}/valuation/assessment",
                    new { rationale = "No credential." })).StatusCode);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                (await anonymous.GetAsync($"/api/opportunities/{opportunityId}/valuation")).StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheAssessmentWritesItsOwnRowAndMovesNoScore()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();

            var before = await CountsAsync(opportunityId);

            var recorded = await RecordAsync(client, opportunityId, "The score must not move.");

            var after = await CountsAsync(opportunityId);

            // The acceptance criterion calls this a unit fact; it is proved here because the claim is about the store, and an
            // in-memory substitute would not be evidence that nothing else was written (DEC-111, DEC-173).
            Assert.Equal(before.Score, after.Score);
            Assert.Equal(before.Expectations, after.Expectations);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            var row = await db.ValuationAssessments
                .AsNoTracking()
                .SingleAsync(assessment => assessment.AssessmentId == recorded.AssessmentId);

            Assert.Equal(recorded.EvidenceFingerprint, row.EvidenceFingerprint);
            Assert.Equal(recorded.AssumptionSetVersion, row.AssumptionSetVersion);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheReadServesTheMaximumPriceAtTheAuthoredMarginAndTheDistanceFromTheClose()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);

            // One recorded session at 400, dated after the onboarding series so it is the *last* close: the distance has a
            // close to measure against, and it is a fact of the record.
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [400m],
                new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();
            var assessment = await RecordAsync(client, opportunityId, "The buy arithmetic reads this row.");

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            Assert.NotNull(read);
            Assert.NotNull(read!.MaximumPrice);

            var arithmetic = read.MaximumPrice!;
            Assert.True(arithmetic.IsAssessable);
            Assert.Null(arithmetic.Refusal);
            Assert.Equal(0.20m, arithmetic.MarginOfSafety);

            // composite × (1 − margin), at the recorded weighted value and at every recorded scenario composite.
            Assert.Equal(assessment.WeightedValue, arithmetic.WeightedValue);
            Assert.Equal(
                Math.Round(assessment.WeightedValue!.Value * 0.8m, 4, MidpointRounding.AwayFromZero),
                arithmetic.MaximumPrice);
            Assert.Equal(3, arithmetic.Scenarios.Count);
            Assert.Equal(
                Math.Round(assessment.BaseComposite!.Value * 0.8m, 4, MidpointRounding.AwayFromZero),
                arithmetic.Scenarios.Single(scenario => scenario.Kind == ValuationScenarioKind.Base).MaximumPrice);

            // The last close and the distance travel beside it: an amount, a percentage and a direction named as a word.
            Assert.Equal(400m, arithmetic.LastClose);
            Assert.NotNull(arithmetic.DistanceAmount);
            Assert.NotNull(arithmetic.DistancePercent);
            Assert.Equal(arithmetic.MaximumPrice!.Value - 400m, arithmetic.DistanceAmount);
            Assert.Equal(
                arithmetic.DistanceAmount < 0m
                    ? ValuationMaximumPriceCalculator.DirectionBelow
                    : ValuationMaximumPriceCalculator.DirectionAbove,
                arithmetic.DistanceDirection);
            Assert.Equal(
                Math.Round(arithmetic.DistanceAmount!.Value / 400m * 100m, 4, MidpointRounding.AwayFromZero),
                arithmetic.DistancePercent);
            Assert.Contains("distance", arithmetic.DistanceStatement, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("not a signal", arithmetic.DistanceStatement, StringComparison.Ordinal);

            // The document's bands are text, and every valuation answer says whose numbers these are.
            Assert.Contains("10–15%", arithmetic.Guidance, StringComparison.Ordinal);
            Assert.Contains("25–35%", arithmetic.Guidance, StringComparison.Ordinal);
            Assert.Contains("recommends nothing", read.Disclosure, StringComparison.Ordinal);
            Assert.Contains("recommends nothing", arithmetic.Disclosure, StringComparison.Ordinal);
            Assert.Contains("version 1", arithmetic.Basis, StringComparison.Ordinal);

            // WAVE-4.7 (WI-0290): the nine-cell grid is derived beside the recorded row, and its base cell is the recorded
            // discounted cash flow's own value — the derived number and the recorded reading are one number at those inputs.
            Assert.NotNull(read.Sensitivity);
            Assert.True(read.Sensitivity!.IsAssessable);
            Assert.Equal(9, read.Sensitivity.Cells.Count);
            Assert.Single(read.Sensitivity.Cells, cell => cell.IsBaseCell);

            var recordedCashFlow = assessment.Scenarios
                .Single(scenario => scenario.Kind == ValuationScenarioKind.Base)
                .Methods.Single(method => method.Method == ValuationMethods.DiscountedCashFlow);

            Assert.Equal(recordedCashFlow.PerShareValue, read.Sensitivity.BasePerShareValue);
            Assert.Equal("Base", read.Sensitivity.Kind.ToString());
            Assert.Contains("nine cells", read.Sensitivity.Note, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task APriceMoveWithNoMethodChangeIsWhatTheComparisonNames()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [400m], new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();

            await RecordAsync(client, opportunityId, "The first look, at a 400 close.");

            // A later session: the close moves, and the inputs the methods read do not.
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [420m], new DateTimeOffset(2026, 1, 12, 0, 0, 0, TimeSpan.Zero));

            await RecordAsync(client, opportunityId, "The same inputs, a later close.");

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            var comparison = read!.Comparison;

            Assert.True(comparison.IsComparable);
            Assert.False(comparison.NothingChanged);
            Assert.Empty(comparison.MovedMethods);
            Assert.True(comparison.PriceMove.Moved);
            Assert.Equal(400m, comparison.PriceMove.FromClose);
            Assert.Equal(420m, comparison.PriceMove.ToClose);
            Assert.Equal(20m, comparison.PriceMove.Amount);
            Assert.Equal(5m, comparison.PriceMove.Percent);
            Assert.Equal(ValuationComparisonCalculator.DirectionUp, comparison.PriceMove.Direction);
            Assert.Contains("no method's value changed", comparison.PriceMove.Statement, StringComparison.Ordinal);
            Assert.True(comparison.SetChange!.SameParameters);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ANewAssumptionVersionIsListedParameterByParameter()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [400m], new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();
            await RecordAsync(client, opportunityId, "The first look.");

            using (var scope = _factory.Services.CreateScope())
            {
                var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
                var replacement = Draft() with
                {
                    MarginOfSafety = 0.25m,
                    Reason = "The margin was raised after the 10-K.",
                };

                var authored = await assumptions.AuthorAsync(opportunityId, replacement, "integration-test");
                Assert.True(authored.StatusCode == 201, authored.Problem);
            }

            await RecordAsync(client, opportunityId, "Reassessed at the new margin.");

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            var setChange = read!.Comparison.SetChange!;

            Assert.False(setChange.SameParameters);
            Assert.Equal(1, setChange.FromVersion);
            Assert.Equal(2, setChange.ToVersion);
            Assert.Contains(setChange.Changes, change => change.Parameter == "marginOfSafety");
            Assert.Contains("parameter(s) differ", read.Comparison.Summary, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheExternalTargetIsQuotedAsExternalAndNeverEntersTheComposite()
    {
        var symbol = CanonicalSeed.NewSymbol();
        Guid? runId = null;

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [400m], new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
            await AuthorAsync(opportunityId);

            using var client = await AnalystAsync();
            var first = await RecordAsync(client, opportunityId, "Before any provider snapshot.");

            // The record holds no snapshot yet: the external figure is a named absence, never a zero.
            var absent = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            Assert.False(absent!.ExternalTarget.IsPresent);
            Assert.Null(absent.ExternalTarget.Value);
            // WAVE-5.2 (WI-0298): a recorded session now carries a snapshot, so the absence names the target price rather
            // than the whole snapshot. Either sentence is the same fact: there is no third-party figure to quote.
            Assert.Contains("target price", absent.ExternalTarget.Absence!, StringComparison.Ordinal);

            runId = await InsertExternalTargetAsync(opportunityId, 520m);

            var read = await client.GetFromJsonAsync<ValuationAssessmentRead>(
                $"/api/opportunities/{opportunityId}/valuation",
                Options);

            var external = read!.ExternalTarget;
            Assert.True(external.IsPresent);
            Assert.Equal(520m, external.Value);
            Assert.Equal("fixture-provider / consensus", external.Source);
            Assert.Equal(new DateTime(2026, 1, 6, 12, 0, 0, DateTimeKind.Utc), external.AsOf);
            Assert.Contains("External:", external.Label, StringComparison.Ordinal);
            Assert.Contains("never enters the composite", external.Label, StringComparison.Ordinal);

            // The third-party figure changed nothing: the same inputs produce the same weighted value and the same fingerprint.
            var second = await RecordAsync(client, opportunityId, "With a provider snapshot recorded beside it.");

            Assert.Equal(first.WeightedValue, second.WeightedValue);
            Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
            Assert.Empty(read.Comparison.MovedMethods);
        }
        finally
        {
            if (runId is { } recordedRun)
            {
                await DeleteRunAsync(recordedRun);
            }

            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<Guid> InsertExternalTargetAsync(Guid opportunityId, decimal targetPrice)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var runId = Guid.NewGuid();
        var retrieved = new DateTimeOffset(2026, 1, 6, 12, 0, 0, TimeSpan.Zero);

        db.ConnectorIngestionRuns.Add(new PIQ.Domain.Connectors.ConnectorIngestionRun
        {
            RunId = runId,
            ProviderId = "fixture-provider",
            Dataset = "quote",
            Category = PIQ.Domain.Connectors.DataCategory.MarketData,
            OpportunityId = opportunityId,
            StartedAt = retrieved,
            CompletedAt = retrieved,
            ItemCount = 1,
            CanonicalRowsWritten = 1,
            Outcome = PIQ.Domain.Connectors.IngestionOutcome.Succeeded,
        });

        db.ConnectorIngestionRecords.Add(new PIQ.Domain.Connectors.ConnectorIngestionRecord
        {
            RecordId = Guid.NewGuid(),
            RunId = runId,
            ProviderId = "fixture-provider",
            Feed = "consensus",
            TermsVersion = "fixture",
            Category = PIQ.Domain.Connectors.DataCategory.MarketData,
            EntityType = nameof(MarketStatistics),
            Fingerprint = new string('a', 64),
            NaturalKey = $"target|{opportunityId:N}",
            EffectiveDate = new DateOnly(2026, 1, 6),
            RetrievedAt = retrieved,
            OpportunityId = opportunityId,
        });

        // WAVE-5.2 (WI-0298): recorded bars now create the snapshot, so the target is written onto the row that exists
        // rather than a second one — the unique index is one snapshot per opportunity, and the suite must respect it.
        var statistics = await db.MarketStatistics
            .FirstOrDefaultAsync(candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId);

        if (statistics is null)
        {
            statistics = new MarketStatistics();
            db.MarketStatistics.Add(statistics);
            db.Entry(statistics).Property("OpportunityId").CurrentValue = opportunityId;
        }

        statistics.TargetPrice = targetPrice;

        await db.SaveChangesAsync();

        return runId;
    }

    private async Task DeleteRunAsync(Guid runId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var run = await db.ConnectorIngestionRuns.FindAsync(runId);

        if (run is not null)
        {
            db.ConnectorIngestionRuns.Remove(run);
            await db.SaveChangesAsync();
        }
    }

    private async Task<(decimal Score, int Expectations)> CountsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        // The score is an owned row on the aggregate and the expectations are its collection: reading them here proves the
        // assessment wrote its own row and nothing beside it.
        return await db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => new ValueTuple<decimal, int>(
                opportunity.Metrics.OpportunityScore,
                opportunity.Expectations.Count))
            .SingleAsync();
    }

    private static async Task<ValuationAssessmentModel> RecordAsync(HttpClient client, Guid opportunityId, string rationale)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/valuation/assessment",
            new { rationale });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"{(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<ValuationAssessmentModel>(body, Options)!;
    }

    private async Task<Guid> SeedAsync(string symbol, bool withStatements)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
        await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, "Sector-" + Guid.NewGuid().ToString("N")[..8], "Application Software");

        if (withStatements)
        {
            await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters(2025));
        }

        return opportunityId;
    }

    private async Task<Guid> AuthorAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
        var store = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var authored = await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test");

        Assert.True(authored.StatusCode == 201, authored.Problem);

        // The row records the set's identifier as well as its version, so the read of the store proves the identifier the
        // service recorded is the one the set carries.
        return await store.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
            .Select(set => set.AssumptionSetId)
            .SingleAsync();
    }

    private static ValuationAssumptionDraft Draft() =>
        new(
            HorizonYears: 3,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                Scenario("Bear", 0.25m, 0.02m, 0.09m),
                Scenario("Base", 0.50m, 0.08m, 0.10m),
                Scenario("Bull", 0.25m, 0.15m, 0.11m),
            ],
            Peers:
            [
                Peer("YUM", 18m, "Company filings, FY2026", "Franchise mix differs."),
                Peer("QSR", 22.5m, "Company filings, FY2026", "Smaller international footprint."),
                Peer("WING", 31.25m, "Company filings, FY2026", "Wingstop has higher growth."),
            ],
            Reason: "The integration suite's authored set, with the peers the cohort is taken over.");

    private static ValuationAssumptionScenarioDraft Scenario(
        string kind,
        decimal probability,
        decimal growth,
        decimal discount) =>
        new(kind, probability, growth, discount, 22.5m, 0.02m);

    private static ValuationAssumptionPeerDraft Peer(string symbol, decimal multiple, string source, string caveat) =>
        new(symbol, "P/E", multiple, source, PeerDate, caveat);

    private static FinancialPeriod[] FourQuarters(int year) =>
    [
        WithFacts(CanonicalSeed.Period(new DateTime(year, 3, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 6, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 9, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
    ];

    private static FinancialPeriod WithFacts(FinancialPeriod period)
    {
        // The seed's builder carries revenue, EPS and free cash flow; the aggregates also read net income (for the derived
        // share count), the balance sheet, depreciation and the dividend (WAVE-4.2).
        period.NetIncome = 100m;
        period.OperatingIncome = 120m;
        period.TotalAssets = 5_000m;
        period.TotalLiabilities = 3_000m;
        period.TotalDebt = 900m;
        period.CashAndEquivalents = 300m;
        period.DepreciationAndAmortization = 20m;
        period.DividendsPerShare = 0.5m;

        return period;
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}

