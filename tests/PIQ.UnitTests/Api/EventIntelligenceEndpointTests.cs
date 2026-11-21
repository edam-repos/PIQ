using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PIQ.Application;
using PIQ.Domain.Security;
using PIQ.WebAPI.Endpoints;

namespace PIQ.UnitTests.Api;

/// <summary>
/// Guards the event-intelligence route contract: every route is mapped with the documented path,
/// methods and capabilities. The routes are asserted on the endpoint metadata rather than by calling them, so the test
/// needs no database, no token and no host — and it fails if a path or a capability is renamed by accident.
/// </summary>
public sealed class EventIntelligenceEndpointTests
{
    [Fact]
    public async Task TheEventIntelligenceSurface_MapsEveryRouteWithItsMethodAndCapability()
    {
        // The application services are registered exactly as the host registers them, because minimal APIs decide
        // whether a parameter is a service or a body from the container: without this the handler signatures would be
        // judged against an empty provider and every request would fail at map time instead of at resolve time.
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddPiqApplication();

        await using var app = builder.Build();

        app.MapPiqEventIntelligenceEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => new RouteShape(
                (endpoint.RoutePattern.RawText ?? string.Empty).TrimEnd('/'),
                string.Join(",", endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []),
                endpoint.Metadata.GetMetadata<IAuthorizeData>()?.Policy ?? string.Empty))
            .ToArray();

        Assert.Equal(6, routes.Length);

        Assert.Contains(
            new RouteShape(
                "/api/events/{eventId:guid}/recalibrate",
                "POST",
                PiqCapabilities.AnalyticsExecute),
            routes);

        // The industry row's key is an integer identity, so it is addressed by a route of its own rather than by the
        // Guid-shaped corporate one (WI-0086).
        // The jsonb metadata ingestion writes is readable through this route (WI-0080).
        Assert.Contains(
            new RouteShape("/api/events/metadata", "GET", PiqCapabilities.OpportunityRead),
            routes);

        Assert.Contains(
            new RouteShape(
                "/api/events/industry/{eventId:int}/recalibrate",
                "POST",
                PiqCapabilities.AnalyticsExecute),
            routes);

        Assert.Contains(
            new RouteShape(
                "/api/opportunities/{opportunityId:guid}/recalibrations",
                "GET",
                PiqCapabilities.OpportunityRead),
            routes);

        Assert.Contains(
            new RouteShape("/api/notifications", "GET", PiqCapabilities.OpportunityRead),
            routes);

        Assert.Contains(
            new RouteShape(
                "/api/notifications/{notificationId:guid}/read",
                "POST",
                PiqCapabilities.OpportunityUpdate),
            routes);
    }

    /// <summary>What one mapped route exposes: its path, its verb and the capability it requires.</summary>
    /// <param name="Pattern">Route pattern without a trailing slash.</param>
    /// <param name="Method">HTTP method the route answers.</param>
    /// <param name="Capability">Authorization policy attached to the route.</param>
    private sealed record RouteShape(string Pattern, string Method, string Capability);
}
