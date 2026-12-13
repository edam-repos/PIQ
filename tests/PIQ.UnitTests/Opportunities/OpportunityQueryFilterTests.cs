using PIQ.Domain.Interfaces;

namespace PIQ.UnitTests.Opportunities;

/// <summary>
/// Pins <c>WAVE-4.16-Refinement</c> (<c>WI-0285</c>, <c>DEC-180</c>): the free-text term is trimmed, an empty or
/// whitespace-only term means "no search" rather than "match nothing", and the inner spaces and case of a company name
/// survive the trip to the repository.
/// </summary>
public sealed class OpportunityQueryFilterTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AnEmptyOrBlankTermMeansNoSearch(string search)
    {
        var filter = new OpportunityQueryFilter(Search: search).Normalized();

        Assert.Null(filter.Search);
        Assert.False(filter.HasSearch);
    }

    [Fact]
    public void AnAbsentTermMeansNoSearch()
    {
        // A separate fact rather than `[InlineData(null)]`: xunit binds a lone `null` to the `params object[]` itself, so
        // the row arrives as a null array and the in-process runner cannot report a failure on it (found 2026-12-13).
        var filter = new OpportunityQueryFilter(Search: null).Normalized();

        Assert.Null(filter.Search);
        Assert.False(filter.HasSearch);
    }

    [Fact]
    public void TheTermIsTrimmedAndItsInnerSpacesAndCaseAreKept()
    {
        var filter = new OpportunityQueryFilter(Search: "  Contoso Widgets  ").Normalized();

        Assert.Equal("Contoso Widgets", filter.Search);
        Assert.True(filter.HasSearch);
    }

    [Fact]
    public void PagingIsClampedAndTheSearchIsCarriedWithIt()
    {
        var filter = new OpportunityQueryFilter(Skip: -10, Take: 9_000, Search: " msft ").Normalized();

        Assert.Equal(0, filter.Skip);
        Assert.Equal(OpportunityQueryFilter.MaxTake, filter.Take);
        Assert.Equal("msft", filter.Search);
    }
}
