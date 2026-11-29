using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Scheduling;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.Infrastructure.Persistence;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the archive lifecycle against the real host (<c>WAVE-3.21</c>, <c>DEC-146</c>): a ticker leaves the default list
/// and its count agrees, <c>includeArchived=true</c> brings it back, the detail stays readable while it is archived,
/// restoring returns the same identifier, a repeat call is a 200 no-op, re-onboarding an archived symbol restores it, and
/// the scheduled reader stops seeing it. Nothing here deletes anything.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityArchiveRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityArchiveRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Archive_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/archive", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Archive_AsTheAnalyst_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/archive", content: null);

        // The analyst holds Opportunity.Read, not Opportunity.Update.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ArchiveAndRestore_AnUnknownIdentifier_Return404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var identifier = Guid.NewGuid();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/opportunities/{identifier}/archive", content: null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/opportunities/{identifier}/restore", content: null)).StatusCode);
    }

    [Fact]
    public async Task AnArchivedTickerLeavesTheListAndItsTotalAndStaysReadableById()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var before = await ReadPageAsync(client, symbol, includeArchived: false);
            Assert.Single(before.Items);

            var archive = await client.PostAsync($"/api/opportunities/{opportunityId}/archive", content: null);
            var archiveBody = await archive.Content.ReadFromJsonAsync<ArchiveBody>();

            Assert.Equal(HttpStatusCode.OK, archive.StatusCode);
            Assert.NotNull(archiveBody);
            Assert.Equal("Archived", archiveBody!.Change);
            Assert.True(archiveBody.IsArchived);
            Assert.True(archiveBody.Changed);
            Assert.Equal(opportunityId, archiveBody.OpportunityId);
            Assert.Equal(symbol, archiveBody.Symbol);
            Assert.NotNull(archiveBody.ArchivedAt);

            // WAVE-3.21 refinement: the archive is attributed to the authenticated principal, not to "unknown". The route
            // read `User.Identity.Name`, which is null because the development token carries its display name as
            // `unique_name`; it now reads the platform's canonical projection.
            Assert.Equal("Development Portfolio Manager", archiveBody.ArchivedBy);

            // The default list hides it, and its total agrees with the page — both read the same filter.
            var tracked = await ReadPageAsync(client, symbol, includeArchived: false);
            Assert.Empty(tracked.Items);
            Assert.Equal(0, tracked.TotalCount);

            // includeArchived=true reads it back with its state, from the same filter that excluded it a moment ago.
            var withArchived = await ReadPageAsync(client, symbol, includeArchived: true);
            var archived = Assert.Single(withArchived.Items);
            Assert.Equal(symbol, archived.Symbol);
            Assert.Equal(1, withArchived.TotalCount);
            Assert.NotNull(archived.ArchivedAt);
            Assert.Equal("Development Portfolio Manager", archived.ArchivedBy);

            // Reads by id and by symbol keep resolving an archived row: the detail shows the state and the history.
            var detail = await client.GetAsync($"/api/opportunities/{opportunityId}");

            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

            var bySymbol = await client.GetAsync($"/api/opportunities/by-symbol/{symbol}");

            Assert.Equal(HttpStatusCode.OK, bySymbol.StatusCode);

            // Restoring returns the same identifier to the ordinary list.
            var restore = await client.PostAsync($"/api/opportunities/{opportunityId}/restore", content: null);
            var restoreBody = await restore.Content.ReadFromJsonAsync<ArchiveBody>();

            Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
            Assert.NotNull(restoreBody);
            Assert.Equal("Restored", restoreBody!.Change);
            Assert.True(restoreBody.Changed);
            Assert.False(restoreBody.IsArchived);
            Assert.Equal(opportunityId, restoreBody.OpportunityId);
            Assert.Null(restoreBody.ArchivedAt);

            var after = await ReadPageAsync(client, symbol, includeArchived: false);
            var restored = Assert.Single(after.Items);
            Assert.Equal(symbol, restored.Symbol);
            Assert.Equal(1, after.TotalCount);
            Assert.Null(restored.ArchivedAt);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ARepeatedArchiveIsANoOpThatReportsTheStateItFound()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var first = await ReadArchiveAsync(client, opportunityId, "archive");
            var second = await ReadArchiveAsync(client, opportunityId, "archive");

            Assert.Equal("Archived", first.Change);
            Assert.True(first.Changed);
            Assert.Equal("AlreadyArchived", second.Change);
            Assert.False(second.Changed);

            // The first archive's instant and principal stand: a second call does not rewrite history.
            Assert.Equal(first.ArchivedAt, second.ArchivedAt);
            Assert.Equal(first.ArchivedBy, second.ArchivedBy);

            var restore = await ReadArchiveAsync(client, opportunityId, "restore");
            var restoreAgain = await ReadArchiveAsync(client, opportunityId, "restore");

            Assert.Equal("Restored", restore.Change);
            Assert.Equal("AlreadyTracked", restoreAgain.Change);
            Assert.False(restoreAgain.Changed);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task OnboardingAnArchivedSymbolRestoresItWithTheSameIdentifier()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            await ReadArchiveAsync(client, opportunityId, "archive");

            // Adding the symbol again is a restore, not a second identity and not a 409: no provider is needed, because
            // the row the platform already holds is the answer.
            var onboard = await client.PostAsJsonAsync("/api/opportunities", new { symbol });
            var body = await onboard.Content.ReadFromJsonAsync<OnboardingBody>();

            Assert.Equal(HttpStatusCode.OK, onboard.StatusCode);
            Assert.NotNull(body);
            Assert.Equal("Restored", body!.Outcome);
            Assert.Equal(opportunityId, body.OpportunityId);
            Assert.Equal(symbol, body.Symbol);

            var page = await ReadPageAsync(client, symbol, includeArchived: false);
            var restored = Assert.Single(page.Items);
            Assert.Equal(symbol, restored.Symbol);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var rows = await db.Opportunities.CountAsync(
                opportunity => opportunity.Identity.Symbol == symbol);

            // The unique symbol index is the guarantee: one ticker, one row, however often it is onboarded.
            Assert.Equal(1, rows);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheScheduledReaderStopsSeeingAnArchivedTicker()
    {
        var archivedSymbol = CanonicalSeed.NewSymbol();
        var trackedSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var archivedId = await CanonicalSeed.CreateOpportunityAsync(_factory, archivedSymbol);
            await CanonicalSeed.CreateOpportunityAsync(_factory, trackedSymbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            await ReadArchiveAsync(client, archivedId, "archive");

            using var scope = _factory.Services.CreateScope();
            var reader = scope.ServiceProvider.GetRequiredService<ITrackedOpportunityReader>();
            var symbols = await reader.ReadSymbolsAsync();

            Assert.DoesNotContain(archivedSymbol, symbols);
            Assert.Contains(trackedSymbol, symbols);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, archivedSymbol);
            await CanonicalSeed.DeleteAsync(_factory, trackedSymbol);
        }
    }

    private static async Task<OpportunityPageBody> ReadPageAsync(
        HttpClient client,
        string symbol,
        bool includeArchived)
    {
        // The read is scoped to the seeded symbol, so another suite seeding rows in parallel cannot change the count this
        // fact compares: page and total are read through the one filter, and both must agree about this ticker.
        var suffix = includeArchived ? "&includeArchived=true" : string.Empty;
        var page = await client.GetFromJsonAsync<OpportunityPageBody>(
            $"/api/opportunities?symbol={symbol}{suffix}");

        Assert.NotNull(page);

        return page!;
    }

    private static async Task<ArchiveBody> ReadArchiveAsync(HttpClient client, Guid opportunityId, string action)
    {
        var response = await client.PostAsync($"/api/opportunities/{opportunityId}/{action}", content: null);
        var body = await response.Content.ReadFromJsonAsync<ArchiveBody>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);

        return body!;
    }

    private sealed record OpportunityPageBody(
        IReadOnlyList<OpportunitySummaryBody> Items,
        int TotalCount);

    private sealed record OpportunitySummaryBody(
        Guid OpportunityId,
        string Symbol,
        DateTimeOffset? ArchivedAt,
        string? ArchivedBy);

    private sealed record ArchiveBody(
        string Change,
        Guid OpportunityId,
        string Symbol,
        DateTimeOffset? ArchivedAt,
        string? ArchivedBy,
        bool IsArchived,
        bool Changed);

    private sealed record OnboardingBody(
        string Outcome,
        Guid? OpportunityId,
        string Symbol,
        int BarsRecorded,
        string? Note);
}
