using Hangfire;
using PIQ.Application.Scheduling;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The operator's scheduler trigger (<c>WAVE-3.34</c>, <c>DEC-158</c>): runs a known recurring job now, so a deployment can be
/// proved or a missed run caught up without waiting for the cron. It names only the platform's own job ids; nothing else can be
/// triggered, and the capability is <c>Administration.Manage</c>.
/// </summary>
public static class SchedulerEndpoints
{
    /// <summary>Maps <c>/api/scheduler/trigger/{jobId}</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqSchedulerEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/api/scheduler/trigger/{jobId}", (string jobId, IRecurringJobManager manager) =>
            {
                if (!PiqRecurringJobIds.All.Contains(jobId, StringComparer.Ordinal))
                {
                    return Results.Problem(
                        title: "Unknown scheduler job.",
                        detail: $"'{jobId}' is not one of the platform's recurring jobs: {string.Join(", ", PiqRecurringJobIds.All)}.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                manager.Trigger(jobId);

                return Results.Accepted(value: new { jobId, triggeredAt = DateTimeOffset.UtcNow });
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("TriggerRecurringJob")
            .WithSummary(
                "Enqueues one of the platform's recurring jobs now, without waiting for its cron. Requires the " +
                "Administration.Manage capability; an unknown job id is 404.");

        return app;
    }
}
