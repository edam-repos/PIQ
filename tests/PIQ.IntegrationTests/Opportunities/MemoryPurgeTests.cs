using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the memory projection's delete-by-opportunity (<c>WAVE-3.38</c>, <c>WI-0072</c>, <c>DEC-162</c>): a purge must take the
/// records that remember the ticker with it, or the erasure leaves summaries behind.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MemoryPurgeTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production PostgreSQL wiring.</param>
    public MemoryPurgeTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheMemoryRecordsOfOneOpportunityAreDeletedAndNoOthers()
    {
        using var scope = _factory.Services.CreateScope();
        var memory = scope.ServiceProvider.GetRequiredService<IMemoryRepository>();

        var target = Guid.NewGuid();
        var other = Guid.NewGuid();

        await memory.AddAsync(Record(target, "SMOKE-MEM-A"));
        await memory.AddAsync(Record(target, "SMOKE-MEM-B"));
        await memory.AddAsync(Record(other, "SMOKE-MEM-C"));

        var deleted = await memory.DeleteByOpportunityAsync(target);

        Assert.Equal(2, deleted);
        Assert.Equal(0, await memory.DeleteByOpportunityAsync(target));

        // The other opportunity's record survives: the delete is scoped, not a truncation.
        Assert.Equal(1, await memory.DeleteByOpportunityAsync(other));
    }

    private static MemoryRecord Record(Guid opportunityId, string symbol) => new()
    {
        MemoryRecordId = Guid.NewGuid(),
        Kind = MemoryRecordKind.Lesson,
        OpportunityId = opportunityId,
        Symbol = symbol,
        Title = $"A lesson about {symbol}",
        Narrative = "Recorded by an integration test, then deleted.",
        Author = "integration-test",
        OccurredAt = DateTime.UtcNow,
        RecordedAt = DateTime.UtcNow,
    };
}
