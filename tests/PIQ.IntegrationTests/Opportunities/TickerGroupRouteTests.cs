using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Opportunities;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves <c>WAVE-4.15</c> over HTTP: a group is created, named uniquely, filled with tracked tickers, moved through its
/// lifecycle, refused when retired, and restored to the state it held before (<c>WI-0270</c>, <c>WI-0271</c>).
/// </summary>
[Trait("Category", "Integration")]
public sealed class TickerGroupRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public TickerGroupRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AGroupIsCreatedNamedUniquelyAndFilledWithTrackedTickers()
    {
        var name = UniqueName();
        using var client = await PmAsync();

        var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name, description = "the four I follow" });
        var body = await created.Content.ReadAsStringAsync();
        Assert.True(created.StatusCode == HttpStatusCode.Created, $"{(int)created.StatusCode}: {body}");

        var group = JsonSerializer.Deserialize<TickerGroupView>(body, Options);
        Assert.NotNull(group);
        Assert.Equal(name, group!.Name);
        Assert.Equal("Active", group.State);
        Assert.Empty(group.MemberOpportunityIds);

        // The name is unique case-insensitively.
        var duplicate = await client.PostAsJsonAsync("/api/ticker-groups", new { name = name.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains(name, await duplicate.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        // A tracked ticker joins it, and joining twice is one membership.
        var first = await FirstVisibleAsync(client);
        var added = await client.PostAsJsonAsync($"/api/ticker-groups/{group.GroupId}/members", new { opportunityId = first });
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);

        var again = await client.PostAsJsonAsync($"/api/ticker-groups/{group.GroupId}/members", new { opportunityId = first });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);

        var read = await client.GetFromJsonAsync<TickerGroupView>($"/api/ticker-groups/{group.GroupId}", Options);
        Assert.NotNull(read);
        Assert.Single(read!.MemberOpportunityIds);

        await client.DeleteAsync($"/api/ticker-groups/{group.GroupId}/members/{first}");
        var emptied = await client.GetFromJsonAsync<TickerGroupView>($"/api/ticker-groups/{group.GroupId}", Options);
        Assert.Empty(emptied!.MemberOpportunityIds);
    }

    [Fact]
    public async Task ARetiredGroupIsReadOnlyUntilItIsRestoredToWhereItWas()
    {
        var name = UniqueName();
        using var client = await PmAsync();

        var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name });
        var group = JsonSerializer.Deserialize<TickerGroupView>(await created.Content.ReadAsStringAsync(), Options);
        Assert.NotNull(group);

        // Inactive first, so the restore has a state to return to.
        var inactive = await client.PostAsJsonAsync(
            $"/api/ticker-groups/{group!.GroupId}/state",
            new { state = "Inactive" });
        Assert.Equal(HttpStatusCode.OK, inactive.StatusCode);

        // Retiring needs a reason.
        var noReason = await client.PostAsJsonAsync(
            $"/api/ticker-groups/{group.GroupId}/state",
            new { state = "Retired" });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var retired = await client.PostAsJsonAsync(
            $"/api/ticker-groups/{group.GroupId}/state",
            new { state = "Retired", reason = "the thesis closed" });
        Assert.Equal(HttpStatusCode.OK, retired.StatusCode);

        var retiredGroup = JsonSerializer.Deserialize<TickerGroupView>(await retired.Content.ReadAsStringAsync(), Options);
        Assert.Equal("Retired", retiredGroup!.State);
        Assert.Equal("the thesis closed", retiredGroup.RetiredReason);

        // A write against a retired group answers 409 naming the state.
        var rename = await client.PutAsJsonAsync($"/api/ticker-groups/{group.GroupId}", new { name = $"{name}-renamed" });
        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);
        Assert.Contains("retired", await rename.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        // Retired groups leave the default list and come back with the flag.
        var listed = await client.GetFromJsonAsync<TickerGroupView[]>("/api/ticker-groups?includeRetired=true", Options);
        Assert.Contains(listed!, entry => entry.GroupId == group.GroupId);

        // Restoring returns it to the state it held before it was retired.
        var restored = await client.PostAsJsonAsync(
            $"/api/ticker-groups/{group.GroupId}/state",
            new { state = "Active" });
        var restoredGroup = JsonSerializer.Deserialize<TickerGroupView>(await restored.Content.ReadAsStringAsync(), Options);
        Assert.Equal("Inactive", restoredGroup!.State);
        Assert.Null(restoredGroup.RetiredReason);
    }

    [Fact]
    public async Task AnAnalystReadsGroupsAndCannotWriteThem()
    {
        using var reader = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var listed = await reader.GetAsync("/api/ticker-groups");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);

        var refused = await reader.PostAsJsonAsync("/api/ticker-groups", new { name = UniqueName() });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    [Fact]
    public async Task OneCallSetsTheMembershipInBothDirections()
    {
        var first = CanonicalSeed.NewSymbol();
        var second = CanonicalSeed.NewSymbol();
        var third = CanonicalSeed.NewSymbol();

        try
        {
            var firstId = await CanonicalSeed.CreateOpportunityAsync(_factory, first);
            var secondId = await CanonicalSeed.CreateOpportunityAsync(_factory, second);
            var thirdId = await CanonicalSeed.CreateOpportunityAsync(_factory, third);

            using var client = await PmAsync();
            var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name = UniqueName() });
            var group = JsonSerializer.Deserialize<TickerGroupView>(await created.Content.ReadAsStringAsync(), Options);
            Assert.NotNull(group);

            // WAVE-4.18 (WI-0286, DEC-182): the editor's Save membership is one call that reconciles the whole list.
            var opened = await client.PutAsJsonAsync(
                $"/api/ticker-groups/{group!.GroupId}/members",
                new { opportunityIds = new[] { firstId, secondId } });

            Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
            var afterOpen = JsonSerializer.Deserialize<TickerGroupView>(await opened.Content.ReadAsStringAsync(), Options);
            Assert.Equal(new[] { firstId, secondId }.OrderBy(id => id).ToArray(), afterOpen!.Members.Select(member => member.OpportunityId).OrderBy(id => id).ToArray());
            Assert.Equal(2, afterOpen.MemberCount);

            // The same call with a different list adds the missing ticker and removes the extra one, in one transaction.
            var reconciled = await client.PutAsJsonAsync(
                $"/api/ticker-groups/{group.GroupId}/members",
                new { opportunityIds = new[] { secondId, thirdId } });

            Assert.Equal(HttpStatusCode.OK, reconciled.StatusCode);
            var afterReconcile = JsonSerializer.Deserialize<TickerGroupView>(await reconciled.Content.ReadAsStringAsync(), Options);
            Assert.Equal(new[] { secondId, thirdId }.OrderBy(id => id).ToArray(), afterReconcile!.Members.Select(member => member.OpportunityId).OrderBy(id => id).ToArray());

            // Repeating it is a no-op that reports the same state.
            var again = await client.PutAsJsonAsync(
                $"/api/ticker-groups/{group.GroupId}/members",
                new { opportunityIds = new[] { secondId, thirdId } });

            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            var afterAgain = JsonSerializer.Deserialize<TickerGroupView>(await again.Content.ReadAsStringAsync(), Options);
            Assert.Equal(2, afterAgain!.MemberCount);

            // An empty list empties the group without deleting it.
            var emptied = await client.PutAsJsonAsync(
                $"/api/ticker-groups/{group.GroupId}/members",
                new { opportunityIds = Array.Empty<Guid>() });

            Assert.Equal(HttpStatusCode.OK, emptied.StatusCode);
            var afterEmpty = JsonSerializer.Deserialize<TickerGroupView>(await emptied.Content.ReadAsStringAsync(), Options);
            Assert.Empty(afterEmpty!.Members);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, first);
            await CanonicalSeed.DeleteAsync(_factory, second);
            await CanonicalSeed.DeleteAsync(_factory, third);
        }
    }

    [Fact]
    public async Task AMembershipThatNamesARowNobodyMaySeeIsRefused()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var hidden = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.SetExchangeAsync(_factory, hidden, null);

            using var client = await PmAsync();
            var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name = UniqueName() });
            var group = JsonSerializer.Deserialize<TickerGroupView>(await created.Content.ReadAsStringAsync(), Options);

            var refused = await client.PutAsJsonAsync(
                $"/api/ticker-groups/{group!.GroupId}/members",
                new { opportunityIds = new[] { hidden } });

            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Contains(symbol, await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ARetiredGroupsMembershipIsReadOnlyAndAnUnknownGroupIsNotFound()
    {
        using var client = await PmAsync();

        var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name = UniqueName() });
        var group = JsonSerializer.Deserialize<TickerGroupView>(await created.Content.ReadAsStringAsync(), Options);
        Assert.NotNull(group);

        await client.PostAsJsonAsync(
            $"/api/ticker-groups/{group!.GroupId}/state",
            new { state = "Retired", reason = "the membership write proof" });

        var retired = await client.PutAsJsonAsync(
            $"/api/ticker-groups/{group.GroupId}/members",
            new { opportunityIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.Conflict, retired.StatusCode);

        var unknown = await client.PutAsJsonAsync(
            $"/api/ticker-groups/{Guid.NewGuid()}/members",
            new { opportunityIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task AGroupReadCarriesEachMembersSymbolAndName()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestTickerProfileAsync(
                _factory,
                opportunityId,
                symbol,
                "Sector-" + Guid.NewGuid().ToString("N")[..8],
                companyName: "Contoso Widgets Group");

            using var client = await PmAsync();

            var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name = UniqueName() });
            var group = JsonSerializer.Deserialize<TickerGroupView>(
                await created.Content.ReadAsStringAsync(),
                Options);

            Assert.NotNull(group);
            await client.PostAsJsonAsync($"/api/ticker-groups/{group!.GroupId}/members", new { opportunityId });

            // WAVE-4.16-Refinement (WI-0285): the picker lists a group's members from the group's own read, with the
            // expanded name — so it never depends on what the list page happened to load.
            var read = await client.GetFromJsonAsync<TickerGroupView>(
                $"/api/ticker-groups/{group.GroupId}",
                Options);

            Assert.NotNull(read);
            var member = Assert.Single(read!.Members);
            Assert.Equal(opportunityId, member.OpportunityId);
            Assert.Equal(symbol, member.Symbol);
            Assert.Equal("Contoso Widgets Group", member.CompanyName);
            Assert.Equal(1, read.MemberCount);
            Assert.Equal([opportunityId], read.MemberOpportunityIds);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static string UniqueName() => $"Groups {Guid.NewGuid():N}"[..20];

    private static async Task<Guid> FirstVisibleAsync(HttpClient client)
    {
        var page = await client.GetFromJsonAsync<PIQ.Application.Opportunities.OpportunityPageModel>(
            "/api/opportunities?take=1",
            Options);

        return page!.Items[0].OpportunityId;
    }

    private Task<HttpClient> PmAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}


