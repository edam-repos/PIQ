using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;
using PIQ.Infrastructure.Search;
using PIQ.IntegrationTests.Security;
using PIQ.WebAPI.Contracts;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Search;

/// <summary>
/// End-to-end verification of the WI-0007/WI-0008 acceptance criteria against a live PostgreSQL instance:
/// the DDL must be applied, ranked phrase search must return highlighted matches, and JSONB containment must
/// isolate payloads. Requires the local <c>piq-postgres</c> container
/// (<c>docker start piq-postgres</c>).
/// </summary>
/// <summary>Requires the compose group (docker compose up -d); excluded by --filter Category!=Integration.</summary>
[Trait("Category", "Integration")]
public sealed class SearchEngineTests : IClassFixture<PiqWebApplicationFactory>
{
    // The API serialises enums as names, so the client must read them the same way.
    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly PiqWebApplicationFactory _factory;

    public SearchEngineTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Search_WithoutApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/search?q=data%20center");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task IndexedDocument_IsRetrievedRankedAndHighlighted_ThroughTheApi()
    {
        var opportunityId = Guid.NewGuid();
        var documentId = Guid.NewGuid();

        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IKnowledgeSearchRepository>();

        try
        {
            await repository.IndexAsync(
            [
                new KnowledgeSearchDocument
                {
                    Id = documentId,
                    OpportunityId = opportunityId,
                    SourceType = SearchSourceType.News,
                    Symbol = "TEST",
                    Title = "Test issuer raises guidance on data center demand",
                    Body = "Test issuer raised quarterly revenue guidance citing accelerated data center demand and supply improvements.",
                    Provider = "integration-test",
                    PublishedAt = DateTime.UtcNow,
                    MetadataJson = """{"sentiment":"positive","confidence":0.82}""",
                },
            ]);

            using var client = await CreateAuthorizedClientAsync();

            var response = await client.GetAsync($"/api/search?q=data%20center&opportunityId={opportunityId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var payload = await response.Content.ReadFromJsonAsync<KnowledgeSearchResponse>(ReadOptions);

            Assert.NotNull(payload);
            var match = Assert.Single(payload!.Results);
            Assert.Equal(documentId, match.Id);
            Assert.Equal(SearchSourceType.News, match.SourceType);
            Assert.True(match.Rank > 0, "ts_rank must return a positive relevance score.");
            Assert.Contains("<mark>", match.Headline, StringComparison.OrdinalIgnoreCase);
        }
        catch (NpgsqlException exception)
        {
            Assert.Fail(
                "PostgreSQL is not reachable. Start the search container with 'docker start piq-postgres' " +
                $"and re-run. Underlying error: {exception.Message}");
        }
        finally
        {
            await repository.DeleteByOpportunityAsync(opportunityId);
        }
    }

    [Fact]
    public async Task EventMetadata_ContainmentQuery_ReturnsOnlyMatchingPayloads()
    {
        var opportunityId = Guid.NewGuid();

        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEventMetadataRepository>();
        var context = scope.ServiceProvider.GetRequiredService<PostgreSqlDbContext>();

        try
        {
            await repository.UpsertAsync(
            [
                new EventMetadataEntry
                {
                    Id = Guid.NewGuid(),
                    OpportunityId = opportunityId,
                    EventType = "GuidanceChange",
                    EventTimestamp = DateTime.UtcNow,
                    Source = "integration-test",
                    PayloadJson = """{"severity":"high","direction":"up"}""",
                },
                new EventMetadataEntry
                {
                    Id = Guid.NewGuid(),
                    OpportunityId = opportunityId,
                    EventType = "InsiderFiling",
                    EventTimestamp = DateTime.UtcNow,
                    Source = "integration-test",
                    PayloadJson = """{"severity":"low","direction":"neutral"}""",
                },
            ]);

            var matches = await repository.FindAsync(new EventMetadataQuery(
                """{"severity":"high"}""",
                OpportunityId: opportunityId));

            var match = Assert.Single(matches);
            Assert.Equal("GuidanceChange", match.EventType);
            Assert.Contains("high", match.PayloadJson, StringComparison.Ordinal);
        }
        catch (NpgsqlException exception)
        {
            Assert.Fail(
                "PostgreSQL is not reachable. Start the search container with 'docker start piq-postgres' " +
                $"and re-run. Underlying error: {exception.Message}");
        }
        finally
        {
            await context.EventMetadata
                .Where(entry => entry.OpportunityId == opportunityId)
                .ExecuteDeleteAsync();
        }
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            PiqSecurityHeaders.ApplicationToken,
            PiqWebApplicationFactory.ApplicationToken);

        var tokenResponse = await client.PostAsJsonAsync("/api/security/development-token", new
        {
            userName = PiqWebApplicationFactory.AnalystUserName,
            password = PiqWebApplicationFactory.AnalystPassword,
        });

        tokenResponse.EnsureSuccessStatusCode();

        var payload = await tokenResponse.Content.ReadFromJsonAsync<SecurityEndpoints.DevelopmentTokenResponse>();
        Assert.NotNull(payload);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.AccessToken);

        return client;
    }
}
