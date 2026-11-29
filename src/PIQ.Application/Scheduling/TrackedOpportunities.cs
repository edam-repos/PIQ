using PIQ.Domain.Models;

namespace PIQ.Application.Scheduling;

/// <summary>
/// The one definition of "tracked" for every scheduled read (<c>WAVE-3.21</c>, <c>DEC-146</c>): an opportunity is tracked
/// while <see cref="OpportunityItem.ArchivedAt"/> is <c>null</c>. It lives here, once, because a job that filtered its own
/// way could keep polling a ticker the platform has stopped tracking — the platform's own evidence would then contradict
/// the list a reader looks at.
/// </summary>
public static class TrackedOpportunities
{
    /// <summary>Restricts a query to the opportunities the platform is still tracking.</summary>
    /// <param name="opportunities">Opportunity query.</param>
    /// <returns>The query with archived rows excluded.</returns>
    public static IQueryable<OpportunityItem> Tracked(this IQueryable<OpportunityItem> opportunities)
    {
        ArgumentNullException.ThrowIfNull(opportunities);

        return opportunities.Where(opportunity => opportunity.ArchivedAt == null);
    }
}
