using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves the notification surface `WI-0029` promises is reachable the way a person reaches it: over HTTP, with the
/// capability a reader holds, filtered to what is still unread, and acknowledgeable exactly once.
/// </summary>
/// <remarks>
/// The row is recorded directly because the four-step pipeline needs a material event, and no connector records a
/// measured impact yet (`PROPOSED` `WI-0085`). What this suite owns is the transport: the route exists, it is guarded,
/// it returns the recorded row as names rather than ordinals, and marking it read is idempotent.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class NotificationEndpointTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public NotificationEndpointTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheUnreadList_ReturnsTheRecordedNotification_AndAcknowledgingItClearsItExactlyOnce()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var notificationId = await RecordNotificationAsync(opportunityId, "Critical");

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var listResponse = await client.GetAsync("/api/notifications?unreadOnly=true&take=50");
            var body = await listResponse.Content.ReadAsStringAsync();
            Assert.True(listResponse.IsSuccessStatusCode, $"{(int)listResponse.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var unread = JsonSerializer.Deserialize<List<UserNotificationModel>>(body, Options);

            Assert.NotNull(unread);
            var raised = Assert.Single(unread!, row => row.NotificationId == notificationId);

            // The severity travels as a name, so a client never has to know the ordinal of "Critical".
            Assert.Equal(NotificationSeverity.Critical, raised.Severity);
            Assert.False(raised.IsRead);
            Assert.Equal(opportunityId, raised.OpportunityId);

            // A reader may see a notification but may not acknowledge one: acknowledging needs `Opportunity.Update`,
            // which the analyst does not hold. The guard is exercised rather than assumed.
            var refused = await client.PostAsync($"/api/notifications/{notificationId}/read", content: null);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

            using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var first = await manager.PostAsync($"/api/notifications/{notificationId}/read", content: null);
            var acknowledged = await first.Content.ReadFromJsonAsync<UserNotificationModel>(Options);

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.NotNull(acknowledged);
            Assert.True(acknowledged!.IsRead);
            Assert.NotNull(acknowledged.ReadAt);

            // Acknowledging twice is not an error, and it does not move the instant the person read it.
            var second = await manager.PostAsync($"/api/notifications/{notificationId}/read", content: null);
            var repeated = await second.Content.ReadFromJsonAsync<UserNotificationModel>(Options);

            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.Equal(acknowledged.ReadAt, repeated!.ReadAt);

            var afterRead = await client.GetFromJsonAsync<List<UserNotificationModel>>(
                "/api/notifications?unreadOnly=true&take=50",
                Options);

            Assert.NotNull(afterRead);
            Assert.DoesNotContain(afterRead!, row => row.NotificationId == notificationId);

            var unknown = await manager.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", content: null);
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheNotificationRoutes_RefuseAnUnauthenticatedCaller()
    {
        using var client = _factory.CreateClient();

        var list = await client.GetAsync("/api/notifications");
        var read = await client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", content: null);

        Assert.Contains(list.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
        Assert.Contains(read.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    [Fact]
    public async Task TheListCanBeScopedToOneOpportunitySoTheDashboardReadsWhatItClaimsToRead()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var firstId = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var secondId = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            var firstNotification = await RecordNotificationAsync(firstId, "Critical");
            var secondNotification = await RecordNotificationAsync(secondId, "Attention");

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var scoped = await client.GetFromJsonAsync<List<UserNotificationModel>>(
                $"/api/notifications?opportunityId={firstId}&take=50",
                Options);

            Assert.NotNull(scoped);
            Assert.Contains(scoped!, row => row.NotificationId == firstNotification);
            Assert.DoesNotContain(scoped!, row => row.NotificationId == secondNotification);
            Assert.All(scoped!, row => Assert.Equal(firstId, row.OpportunityId));

            // An opportunity with nothing recorded is an empty list, not the other opportunity's row.
            var otherScope = await client.GetFromJsonAsync<List<UserNotificationModel>>(
                $"/api/notifications?opportunityId={Guid.NewGuid()}&take=50",
                Options);

            Assert.NotNull(otherScope);
            Assert.Empty(otherScope!);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    private async Task<Guid> RecordNotificationAsync(Guid opportunityId, string severity)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var notification = new UserNotification
        {
            NotificationId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            Title = "Event recalibration",
            Message = "A materially negative event moved this opportunity's scores.",
            Severity = severity,
            IsRead = false,
            CreatedAt = DateTime.UtcNow,
        };

        db.UserNotifications.Add(notification);
        await db.SaveChangesAsync(CancellationToken.None);

        return notification.NotificationId;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
