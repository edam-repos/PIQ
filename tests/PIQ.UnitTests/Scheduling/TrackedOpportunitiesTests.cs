using PIQ.Application.Scheduling;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Pins the one definition of "tracked" (<c>WAVE-3.21</c>, <c>DEC-146</c>): the ingestion reader and the memory
/// maintenance job share it, so an archived ticker stops being polled and stops being reindexed — archive means "stop
/// tracking", not "hide from the list".
/// </summary>
public sealed class TrackedOpportunitiesTests
{
    private static readonly DateTimeOffset ArchivedAt = new(2026, 11, 29, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheTrackedQueryKeepsATrackedOpportunity()
    {
        var rows = new[] { Opportunity("PIQX", archivedAt: null) }
            .AsQueryable()
            .Tracked()
            .ToArray();

        var opportunity = Assert.Single(rows);
        Assert.Equal("PIQX", opportunity.Identity.Symbol);
    }

    [Fact]
    public void TheTrackedQueryDropsAnArchivedOpportunity()
    {
        var rows = new[]
            {
                Opportunity("KEEP", archivedAt: null),
                Opportunity("GONE", ArchivedAt),
            }
            .AsQueryable()
            .Tracked()
            .ToArray();

        var opportunity = Assert.Single(rows);
        Assert.Equal("KEEP", opportunity.Identity.Symbol);
    }

    [Fact]
    public void ClearingTheArchiveInstantMakesTheRowTrackedAgain()
    {
        var restored = Opportunity("BACK", ArchivedAt);
        restored.ArchivedAt = null;
        restored.ArchivedBy = null;

        var rows = new[] { restored }.AsQueryable().Tracked().ToArray();

        Assert.Single(rows);
        Assert.Equal("BACK", rows[0].Identity.Symbol);
        Assert.Null(rows[0].ArchivedBy);
    }

    private static OpportunityItem Opportunity(string symbol, DateTimeOffset? archivedAt) => new()
    {
        OpportunityId = Guid.NewGuid(),
        Identity = new SecurityIdentity { Symbol = symbol },
        ArchivedAt = archivedAt,
        ArchivedBy = archivedAt is null ? null : "pm",
    };
}
