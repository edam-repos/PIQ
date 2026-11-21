using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Memory;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Search;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Memory;

/// <summary>
/// Proves <c>WI-0033</c> against PostgreSQL and SQL Server: a memory record is written down through the API, found again by
/// <c>tsvector</c> ranking, filtered by opportunity and kind, and — the point of <c>DEC-045</c> — a lesson outlives the
/// opportunity that taught it while the facts it is about stay in the store that owns them.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MemoryRecordTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence, search and memory wiring.</param>
    public MemoryRecordTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARecordedLessonIsWrittenDownAndFoundByTsvectorSearch()
    {
        var token = "PIQMEM" + Guid.NewGuid().ToString("N")[..12];
        Guid? recorded = null;

        try
        {
            using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var response = await manager.PostAsJsonAsync("/api/memory/records", new
            {
                kind = "Lesson",
                symbol = "msft",
                title = "The premium paid for an assumption nobody re-checked",
                narrative = $"The {token} covered call paid for a thesis the filing later contradicted; size the position against the assumption count, not the premium.",
                evidenceFingerprints = new[] { "assessment-fingerprint", "assessment-fingerprint" },
                occurredAt = "2026-03-16T00:00:00Z",
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var created = await response.Content.ReadFromJsonAsync<MemoryRecordResponseDto>(Options);

            Assert.NotNull(created);
            Assert.NotEqual(Guid.Empty, created!.MemoryRecordId);
            Assert.Equal("MSFT", created.Symbol);
            Assert.Equal("Development Portfolio Manager", created.Author);
            Assert.Single(created.EvidenceFingerprints);
            recorded = created.MemoryRecordId;

            // The record is read back by identity, and by a tsvector search over the narrative it was written in.
            var byId = await manager.GetFromJsonAsync<MemoryRecordResponseDto>(
                $"/api/memory/records/{created.MemoryRecordId}",
                Options);

            Assert.NotNull(byId);
            Assert.Equal(created.Title, byId!.Title);

            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var hits = await analyst.GetFromJsonAsync<MemorySearchResponseDto>(
                $"/api/memory/search?q={Uri.EscapeDataString(token)}&take=10",
                Options);

            Assert.NotNull(hits);

            var hit = Assert.Single(hits!.Results);

            Assert.Equal(created.MemoryRecordId, hit.ReferenceId);
            Assert.Equal("MemoryRecord", hit.Source);
            Assert.True(hit.Rank > 0);
            Assert.Contains("<mark>", hit.Snippet, StringComparison.OrdinalIgnoreCase);
            Assert.Null(hits.Note);

            // A kind filter that does not match reports nothing — the record is a Lesson, not a post-mortem.
            var other = await analyst.GetFromJsonAsync<MemorySearchResponseDto>(
                $"/api/memory/search?q={Uri.EscapeDataString(token)}&kind=PostMortem",
                Options);

            Assert.NotNull(other);
            Assert.Empty(other!.Results);
            Assert.Contains("An empty result is a fact", other.Note, StringComparison.Ordinal);
        }
        finally
        {
            if (recorded is { } id)
            {
                await DeleteRecordAsync(id);
            }
        }
    }

    [Fact]
    public async Task ALessonOutlivesTheOpportunityThatTaughtIt()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var token = "PIQMEM" + Guid.NewGuid().ToString("N")[..12];
        Guid? recorded = null;

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var response = await manager.PostAsJsonAsync("/api/memory/records", new
            {
                kind = "PostMortem",
                opportunityId,
                symbol,
                title = "The thesis was right and the position was wrong",
                narrative = $"The {token} position was sized for the thesis that held, not for the drawdown that arrived first.",
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var created = await response.Content.ReadFromJsonAsync<MemoryRecordResponseDto>(Options);
            recorded = created?.MemoryRecordId;

            // The opportunity goes away; the lesson does not (DEC-045).
            await CanonicalSeed.DeleteAsync(_factory, symbol);

            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var hits = await analyst.GetFromJsonAsync<MemorySearchResponseDto>(
                $"/api/memory/search?q={Uri.EscapeDataString(token)}",
                Options);

            Assert.NotNull(hits);
            var hit = Assert.Single(hits!.Results);

            Assert.Equal(recorded, hit.ReferenceId);
            Assert.Equal(opportunityId, hit.OpportunityId);
        }
        finally
        {
            if (recorded is { } id)
            {
                await DeleteRecordAsync(id);
            }
        }
    }

    [Fact]
    public async Task WritingDownALessonNeedsTheThesisModifyCapabilityAndATitleAndANarrative()
    {
        using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var refused = await analyst.PostAsJsonAsync("/api/memory/records", new
        {
            kind = "Lesson",
            symbol = "MSFT",
            title = "A lesson",
            narrative = "A narrative.",
        });

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var incomplete = await manager.PostAsJsonAsync("/api/memory/records", new
        {
            kind = "Lesson",
            symbol = "MSFT",
            title = "   ",
            narrative = "A narrative.",
        });

        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);

        // No query is not an error: it answers with what to do instead of matching the whole table.
        var noQuery = await analyst.GetFromJsonAsync<MemorySearchResponseDto>("/api/memory/search", Options);

        Assert.NotNull(noQuery);
        Assert.Empty(noQuery!.Results);
        Assert.Contains("Supply a 'q' search term", noQuery.Note, StringComparison.Ordinal);
    }

    private async Task DeleteRecordAsync(Guid memoryRecordId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PostgreSqlDbContext>();
        var record = await context.MemoryRecords.FirstOrDefaultAsync(row => row.MemoryRecordId == memoryRecordId);

        if (record is not null)
        {
            context.MemoryRecords.Remove(record);
            await context.SaveChangesAsync();
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }

    /// <summary>Response body of a recorded memory, as the wire carries it.</summary>
    /// <param name="MemoryRecordId">Identity of the record.</param>
    /// <param name="Kind">Kind of memory.</param>
    /// <param name="OpportunityId">Opportunity it is about.</param>
    /// <param name="Symbol">Instrument it came from.</param>
    /// <param name="Title">Headline.</param>
    /// <param name="Author">Principal that wrote it.</param>
    /// <param name="OccurredAt">When it applies.</param>
    /// <param name="RecordedAt">When it was recorded.</param>
    /// <param name="EvidenceFingerprints">Fingerprints it cites.</param>
    public sealed record MemoryRecordResponseDto(
        Guid MemoryRecordId,
        MemoryRecordKind Kind,
        Guid? OpportunityId,
        string Symbol,
        string Title,
        string Author,
        DateTime OccurredAt,
        DateTime RecordedAt,
        IReadOnlyList<string> EvidenceFingerprints);

    /// <summary>Response body of a memory search.</summary>
    /// <param name="Query">What was searched for.</param>
    /// <param name="Results">Ranked hits.</param>
    /// <param name="Note">What an empty result means.</param>
    public sealed record MemorySearchResponseDto(
        string Query,
        IReadOnlyList<MemorySearchResultDto> Results,
        string? Note);

    /// <summary>One ranked hit.</summary>
    /// <param name="ReferenceId">Identifier of the record or document.</param>
    /// <param name="Source">Which store owns it.</param>
    /// <param name="Title">Headline.</param>
    /// <param name="Snippet">Highlighted fragment.</param>
    /// <param name="Rank">Relevance.</param>
    /// <param name="OpportunityId">Opportunity it belongs to.</param>
    /// <param name="OccurredAt">When it was written or published.</param>
    public sealed record MemorySearchResultDto(
        Guid ReferenceId,
        string Source,
        string Title,
        string Snippet,
        float Rank,
        Guid? OpportunityId,
        DateTime OccurredAt);
}

