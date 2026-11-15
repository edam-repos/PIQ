namespace PIQ.WebAPI.Contracts;

/// <summary>
/// Read projection of a canonical <see cref="PIQ.Domain.Models.OpportunityItem"/> for API consumers.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker symbol from the security identity.</param>
/// <param name="CompanyName">Registered company name.</param>
/// <param name="Sector">Sector classification.</param>
public sealed record OpportunitySummary(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    string Sector);

/// <summary>
/// Result envelope for opportunity queries.
/// </summary>
/// <param name="Items">Opportunity summaries matching the query.</param>
/// <param name="Note">Optional diagnostic note describing the state of the repository.</param>
public sealed record OpportunityCollectionResponse(
    IReadOnlyList<OpportunitySummary> Items,
    string? Note);
