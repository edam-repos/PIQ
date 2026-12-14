using PIQ.Application.MarketData;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The two-store reconciliation read (<c>WAVE-5.2</c>, <c>WI-0299</c>): what each ingestion run wrote to the system of record and to
/// the search projection, and what the projection holds now. Read-only; <c>Opportunity.Read</c>.
/// </summary>
public static class IngestionHistoryEndpoints
{
    /// <summary>Maps <c>/api/connectors/ingestion-runs/{opportunityId}</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqIngestionHistoryEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/connectors/ingestion-runs/{opportunityId:guid}", async (
                Guid opportunityId,
                int? take,
                IIngestionHistoryService service,
                CancellationToken cancellationToken) =>
            {
                var read = await service
                    .GetAsync(opportunityId, take ?? 10, cancellationToken)
                    .ConfigureAwait(false);

                return read is null
                    ? Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(read);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithTags("Connectors")
            .WithName("GetIngestionRuns")
            .WithSummary(
                "Reads the reconciliation of one opportunity's ingestion runs: for each of the most recent runs, the provider and " +
                "dataset, the instant, the outcome, how many canonical rows and how many search documents it wrote, and the " +
                "shortfall or failure as a sentence — together with the number of documents the search projection holds now. A run " +
                "whose projection fell short is PartiallySucceeded with the counts named, so the two stores' disagreement is " +
                "detectable rather than silent. Requires the Opportunity.Read capability.");

        return app;
    }
}
