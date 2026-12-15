using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Bus;
using PIQ.Application;
using PIQ.Application.Scheduling;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Domain.Search;
using PIQ.Infrastructure.Catalog;
using PIQ.Infrastructure.Configuration;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Persistence;
using PIQ.Infrastructure.Search;
using PIQ.Messaging.RabbitMq;
using PIQ.WebAPI.Contracts;
using PIQ.WebAPI.ClientHosting;
using PIQ.WebAPI.Configuration;
using PIQ.WebAPI.Endpoints;
using PIQ.WebAPI.Scheduling;
using PIQ.WebAPI.Security;

// Development secrets live in the git-ignored .env (the same file the compose group reads), never in the
// committed JSON: the connection strings carry ${NAME} placeholders that are resolved here from the environment.
DotEnvFile.Load();

var builder = WebApplication.CreateBuilder(args);

EnvironmentPlaceholders.ApplyTo(
    builder.Configuration,
    [
        "ConnectionStrings:SqlServerConnection",
        "ConnectionStrings:PostgreSqlConnection",
        "ConnectionStrings:PiqCatalog",
        "Authentication:LocalDevelopment:SigningKey",
        "PIQ:Security:Default:ApplicationToken",
        "PIQ:Security:Default:Users:0:Password",
        "PIQ:Security:Default:Users:1:Password",
        "PIQ:Security:Default:Users:2:Password",
    ]);

// Free-tier provider credentials are optional by design: a host without a Finnhub, FRED or SEC key still
// starts, and the capability router reports the narrower platform instead of pretending otherwise. Each is
// declared in .env.example and resolved here, so no key is ever compiled into the assembly (DEC-015, DEC-016).
EnvironmentPlaceholders.ApplyOptionalTo(
    builder.Configuration,
    [
        "ApiKeys:Finnhub",
        "ApiKeys:Fred",
        "PIQ:Connectors:Sec:UserAgent",
        "PIQ:Agents:Bus:RabbitMq:Password",
    ]);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// WAVE-6.9 (WI-0336): a parameter that cannot be bound is the caller's 400, not the server's 500.
builder.Services.AddExceptionHandler<PIQ.WebAPI.Errors.PiqExceptionHandler>();

// Enums travel as names over the wire so capability and agent-role vocabularies stay readable.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Security Connector Framework: Default Security Provider, JWT bearer authentication for Entra ID and
// local development issuers, and one capability-based authorization policy per platform capability.
builder.Services.AddPiqSecurity(builder.Configuration);

// The WASM client runs on its own origin during development, so the host needs a policy to permit that call.
// The origins come from PIQ:Cors:AllowedOrigins, there is no wildcard and no credential (DEC-062).
builder.Services.AddPiqClientCors(builder.Configuration);

// Relational system of record: EF Core 10 with the canonical opportunity mappings.
builder.Services.AddPiqSqlServerPersistence(builder.Configuration);

// Application layer: the canonical repository read models, financial history and growth, the living thesis and
// its lifecycle and health scoring (WAVE-1.3).
builder.Services.AddPiqApplication();

// Agent layer (WAVE-1.5): the provider-agnostic model seam with its deterministic stub, one bounded inbox and one
// bounded replies queue per role, the turn executor and its audit sink. No package and no network: the runtime is a
// procurement decision that has not been made (DEC-046). PIQ:Agents:Enabled gates every turn.
builder.Services.AddPiqAgentEngine(builder.Configuration);

// WAVE-6.1 (WI-0305): the host drives the turn loop. The engine stays host-free; this registration is the one place that decides
// the loop runs, and it is idle unless PIQ:Agents:Enabled is on.
builder.Services.AddHostedService<PIQ.WebAPI.Hosting.AgentTurnLoopService>();

// Agent message bus (WAVE-2.1, DEC-096/DEC-097): the transport is configuration. The default is the in-process
// channels; a host configured for RabbitMQ replaces that one registration with the broker transport, behind the same
// PIQ-owned contract. Nothing connects until the first publish or subscription, so a broker that is down never stops
// the API and a host with no broker still answers.
if (AgentBusOptions.ParseTransport(builder.Configuration["PIQ:Agents:Bus:Transport"]) == AgentBusTransport.RabbitMq)
{
    builder.Services.AddPiqRabbitMqAgentBus(builder.Configuration);
}

// Search & metadata engine: PostgreSQL tsvector full-text search and JSONB event payloads.
builder.Services.AddPiqPostgreSqlSearch(builder.Configuration);

// WAVE-6.2 (WI-0033): the turn history is durable. The search store is configured, so the engine's in-memory sink and reader are
// replaced by the durable store — the adapter creates a scope per call because the engine holds its sink as a singleton.
builder.Services.TryAddScoped<PIQ.Domain.Interfaces.IAgentTurnPersistence, PIQ.Infrastructure.Search.PostgreSqlAgentTurnPersistence>();
builder.Services.RemoveAll<PIQ.AgentEngine.Audit.IAgentTurnAuditSink>();
builder.Services.RemoveAll<PIQ.AgentEngine.Audit.IAgentTurnReader>();
builder.Services.AddSingleton<PIQ.WebAPI.Hosting.DurableAgentTurnStore>();
builder.Services.AddSingleton<PIQ.AgentEngine.Audit.IAgentTurnAuditSink>(provider => provider.GetRequiredService<PIQ.WebAPI.Hosting.DurableAgentTurnStore>());
builder.Services.AddSingleton<PIQ.AgentEngine.Audit.IAgentTurnReader>(provider => provider.GetRequiredService<PIQ.WebAPI.Hosting.DurableAgentTurnStore>());

// Unstructured content catalog: filings, transcripts and research reports via Edam.Data.Catalog.
builder.Services.AddPiqContentCatalog(builder.Configuration);

// Provider-agnostic data acquisition: the capability router, the connectors that serve it and the single
// ingestion path into the three sinks (PIQ 07). Unconfigured providers stay registered but invisible to
// capability resolution, so a missing key narrows the platform instead of breaking it.
builder.Services.AddPiqConnectors(builder.Configuration);

// Background scheduler: Hangfire on the SQL Server system of record, hosting the recurring ingestion jobs.
// Disabled unless PIQ:Scheduling:Enabled is true, so a host without the system of record still starts.
var schedulingOptions = builder.Configuration.GetSection(SchedulingOptions.SectionName).Get<SchedulingOptions>()
                        ?? new SchedulingOptions();

builder.Services.AddPiqScheduling(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();

// The Blazor WebAssembly bundle, when this deployment carries one in wwwroot (WAVE-3.3-Refinement, DEC-124).
// It must be registered BEFORE routing: the SPA fallback is a catch-all endpoint, and the static-file middleware
// defers to any endpoint routing has already selected — so an asset requested after routing would reach the fallback
// instead of the file (the boot failure WAVE-3.6 fixed). Static files also come before the application-token
// checkpoint, because an asset download carries no platform credential, exactly as a CORS preflight does not
// (DEC-062). A host with no wwwroot is unchanged: the middleware finds nothing and the API answers as before.
app.UsePiqClientBundle();

// Application token validation must precede authentication so no caller reaches identity resolution or
// business functions without a valid platform credential (PIQ 06, §3.1).
app.UseRouting();

// CORS runs before the application-token checkpoint: a browser preflight carries no credential by design, so
// the policy must answer it rather than the gateway refusing it (DEC-062).
app.UseCors(PiqCorsOptions.PolicyName);

app.UsePiqSecurity();

app.MapGet("/health", (IHostEnvironment environment) => Results.Ok(new
    {
        status = "healthy",
        environment = environment.EnvironmentName,
        service = "PIQ.WebAPI",
    }))
    .AllowAnonymous()
    .WithName("GetHealth")
    .WithTags("Diagnostics");

app.MapPiqSecurityEndpoints();

// Canonical opportunity repository (WI-0019, WI-0020), thesis management engine (WI-0021 … WI-0023) and the composite
// intelligence surface (WI-0025): the endpoints that replace the WAVE-1.1 placeholders. Handlers are thin projections
// over the application services.
app.MapPiqOpportunityEndpoints();
app.MapPiqConnectorEndpoints();
app.MapPiqCatalogEndpoints();
app.MapPiqRefreshPolicyEndpoints();
app.MapPiqSchedulerEndpoints();
app.MapPiqThesisEndpoints();
app.MapPiqAnalyticsEndpoints();
app.MapPiqAttributionEndpoints();
app.MapPiqExpectationEndpoints();
app.MapPiqEventIntelligenceEndpoints();

// Recorded daily bars (WAVE-1.17, WI-0099): the series the dashboard's quote and volume panel draws, and the one
// WAVE-1.18's candlestick chart will read. A read over TradeBars; no migration and no write path.
app.MapPiqBarSeriesEndpoints();
app.MapPiqBulkHistoryEndpoints();
app.MapPiqAgentTurnEndpoints();
app.MapPiqScoringWeightEndpoints();
app.MapPiqValuationPassEndpoints();
app.MapPiqIngestionHistoryEndpoints();

// Recorded option contracts (WAVE-1.18, WI-0038): the strikes, expirations, implied volatilities and Greeks the
// volatility surface and the Greeks heatmap plot. A read over OptionContracts; no migration and no write path.
app.MapPiqOptionChainEndpoints();

// Recorded backtesting (WAVE-2.3, WI-0128 … WI-0131): the platform evaluates a recorded rule set over recorded bars.
// An analytic over TradeBars with its inputs and evidence; no migration and no write path.
app.MapPiqBacktestEndpoints();

// Recorded portfolio-risk analytics (WAVE-2.4, WI-0132 … WI-0135): correlation over a named cohort, concentration over
// recorded sectors and exposure over a recorded option chain. Reads and platform arithmetic; no position model exists.
app.MapPiqRiskAnalyticsEndpoints();
app.MapPiqOptionExposureEndpoints();

// Statistical model (WAVE-3.1, WI-0140 … WI-0144) and the MOIF weight proposal (WAVE-3.2, WI-0145 … WI-0148): a linear
// model fitted over recorded windows with a time-ordered hold-out, the recorded analogue search, and a calibration loop
// that records what it proposes and applies nothing. Reads and platform arithmetic; no package, no migration.
app.MapPiqRiskModelEndpoints();

// Digital Investment Memory (WAVE-1.5, WI-0033): the post-mortems, lessons and outcome narratives the platform writes
// down, searched together with the facts it indexed.
app.MapPiqMemoryEndpoints();

// Forecasting variance (WAVE-1.5, WI-0034): what the recorded forecasts got right, recorded as a learning log.
app.MapPiqForecastVarianceEndpoints();

// Valuation inputs and the peer cohort (Stage 4, WAVE-4.1, WI-0239/WI-0240): what the record holds for each of PIQ 09's
// methods, which of them it supports today, and the sector cohort the multiples are taken over. Reads of recorded facts:
// no provider, no parameter, no migration.
app.MapPiqValuationEndpoints();

// PIQ 09 §3.5's cup-and-handle state (WAVE-4.9, DEC-187): a geometry measured over recorded sessions. It is a state, never a
// signal, and it never enters or moves a valuation. Opportunity.Read to read; no provider, no write, no migration.
app.MapPiqTechnicalEndpoints();

// The analyst's ticker groups (WAVE-4.15, WI-0270/WI-0271): named sets of tracked tickers with a lifecycle, so a reader can
// work with a group instead of the whole store. Opportunity.Read to read, Opportunity.Update to write (D13).
app.MapPiqTickerGroupEndpoints();

// The panel registry (WAVE-4.17): a main panel's state is recorded, not decided by markup, so a panel can be written in the
// open and promoted without a deployment. Read under Opportunity.Read; the change needs Administration.Manage.
app.MapPiqPanelEndpoints();

// The SPA fallback (WAVE-3.3-Refinement, DEC-124): a navigation path the API does not own answers the bundle's
// index.html, while an unmatched path under /api stays a JSON 404. Mapped last, so it never shadows a real route.
app.MapPiqClientFallback();

var search = app.MapGroup("/api/search").WithTags("Search");

search.MapGet("/", async (
        string? q,
        int? limit,
        SearchSourceType? sourceType,
        Guid? opportunityId,
        IKnowledgeSearchRepository repository,
        CancellationToken cancellationToken) =>
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Results.Ok(new KnowledgeSearchResponse(
                string.Empty,
                Array.Empty<KnowledgeSearchResult>(),
                "Supply a 'q' search term. The index is populated by the provider connectors delivered in WAVE-1.2."));
        }

        var query = new KnowledgeSearchQuery(q, limit ?? 20, sourceType, opportunityId);
        var results = await repository.SearchAsync(query, cancellationToken).ConfigureAwait(false);

        return Results.Ok(new KnowledgeSearchResponse(
            query.Query,
            results,
            results.Count == 0
                ? "No indexed document matched. Analytics determine facts; an empty result is a fact, not a guess."
                : null));
    })
    .RequireAuthorization(PiqCapabilities.OpportunityRead)
    .WithName("SearchKnowledge")
    .WithSummary("Ranked full-text search over news, filings and transcripts. Requires the Opportunity.Read capability.");

app.MapPiqAgentExecuteEndpoints();

// Whether the agent layer may answer turns is configuration, not a build property, so it is reported at startup
// rather than discovered as a 501 later (DEC-046 keeps the runtime itself an open decision).
using (var scope = app.Services.CreateScope())
{
    var agentOptions = scope.ServiceProvider.GetRequiredService<AgentOptions>();
    var busOptions = scope.ServiceProvider.GetRequiredService<AgentBusOptions>();
    var bus = scope.ServiceProvider.GetRequiredService<IAgentMessageBus>();

    app.Logger.LogInformation(
        "Agent engine {State}: model client {ModelClient}, {Roles} role queue(s) of {Capacity}, turn timeout {Timeout}s, temperature ceiling {Ceiling}",
        agentOptions.Enabled ? "enabled" : "disabled (PIQ:Agents:Enabled=false)",
        agentOptions.ModelClientId,
        Enum.GetValues<PiqAgentRole>().Count(role => role != PiqAgentRole.Platform),
        agentOptions.ChannelCapacity,
        agentOptions.TurnTimeoutSeconds,
        agentOptions.TemperatureCeiling);

    // The transport is a configuration fact, reported rather than discovered when the first message vanishes. The
    // queue prefix and the lazy-connect behaviour are named; no broker credential is ever logged.
    app.Logger.LogInformation(
        "Agent message bus {Transport} (configured {Configured}), queue prefix {QueuePrefix}, duplicate window {DedupeWindow}; {State}",
        bus.TransportName,
        busOptions.Transport,
        busOptions.QueuePrefix,
        busOptions.DedupeWindow,
        bus.IsStarted
            ? "connected"
            : string.IsNullOrEmpty(bus.UnavailableReason)
                ? "connects on first publish or subscription"
                : bus.UnavailableReason);
}

// A deployment that serves the client from an origin the policy does not name fails in the browser as a network
// error rather than a 403, so the boundary is reported at startup instead of being discovered in the dev tools
// (DEC-062). An empty list is the safe default: no cross-origin caller is allowed.
var corsOptions = builder.Configuration.GetSection(PiqCorsOptions.SectionName).Get<PiqCorsOptions>()
                  ?? new PiqCorsOptions();

app.Logger.LogInformation(
    "Client CORS policy '{Policy}' allows {Count} origin(s): {Origins}",
    PiqCorsOptions.PolicyName,
    corsOptions.AllowedOrigins.Count,
    corsOptions.AllowedOrigins.Count == 0
        ? "none — a cross-origin browser client will be refused"
        : string.Join(", ", corsOptions.AllowedOrigins));

// A bundle that is absent is a named absence, not an empty page (DEC-090, DEC-094): the deployment says here whether
// it serves the client, and the first navigation to a non-API path answers the same fact as a problem document.
var clientBundleFiles = ClientBundleHosting.CountBundleFiles(app.Environment);

app.Logger.LogInformation(
    "Client bundle {State}: {Files} file(s) under {Root}",
    clientBundleFiles == 0
        ? "not hosted here — this host answers the API only"
        : "hosted from this origin",
    clientBundleFiles,
    app.Environment.WebRootPath ?? "(no wwwroot)");

// Which backing services this host is bound to is a deployment fact, not a secret (WAVE-3.4, DEC-125). The hosted
// group deliberately borrows the development search, catalog and broker; a reader should see that at startup rather
// than infer it from a compose file. Only host and database are printed — BackingServiceSummary reads nothing else,
// so a password cannot reach this line (WI-0166).
var busTransport = builder.Configuration["PIQ:Agents:Bus:Transport"] ?? "inprocess";
var busHost = builder.Configuration["PIQ:Agents:Bus:RabbitMq:Host"] ?? "localhost";
var busPort = builder.Configuration["PIQ:Agents:Bus:RabbitMq:Port"] ?? "5672";

app.Logger.LogInformation(
    "Backing services: system of record {SystemOfRecord}; search {Search}; catalog {Catalog}; agent bus {Bus}",
    BackingServiceSummary.Describe(
        builder.Configuration.GetConnectionString("SqlServerConnection"), "Server", "Database"),
    BackingServiceSummary.Describe(
        builder.Configuration.GetConnectionString("PostgreSqlConnection"), "Host", "Database"),
    BackingServiceSummary.Describe(
        builder.Configuration.GetConnectionString("PiqCatalog"), "Server", "Database"),
    string.Equals(busTransport, "inprocess", StringComparison.OrdinalIgnoreCase)
        ? "in-process (no broker)"
        : $"{busTransport} at {busHost}:{busPort}");

if (schedulingOptions.Enabled)
{
    app.MapPiqSchedulerDashboard(schedulingOptions);
    app.Services.RegisterPiqRecurringJobs();

    app.Logger.LogInformation(
        "Ingestion scheduler enabled: dashboard at {DashboardPath}, recurring jobs {Jobs}",
        schedulingOptions.DashboardPath,
        string.Join(", ", new[]
        {
            PiqRecurringJobIds.MarketDataHourly,
            PiqRecurringJobIds.NewsHourly,
            PiqRecurringJobIds.EndOfDayIndexing,
            PiqRecurringJobIds.ConnectorAuditWeekly,
            PiqRecurringJobIds.MemoryMaintenanceMonthly,
            PiqRecurringJobIds.TierRefresh,
        }));
}
else
{
    app.Logger.LogInformation(
        "Ingestion scheduler disabled (PIQ:Scheduling:Enabled=false); no jobs will be enqueued by this host");
}

// Which connectors this host can actually use is configuration, not a build property, so it is reported at
// startup instead of being discovered later as an empty category (PIQ 07 §3).
using (var scope = app.Services.CreateScope())
{
    var registry = scope.ServiceProvider.GetRequiredService<IConnectorProviderRegistry>();

    foreach (var availability in registry.Availability)
    {
        app.Logger.LogInformation(
            "Connector {ProviderId} ({DisplayName}) is {State}; categories {Categories}; provenance feed {Feed}",
            availability.ProviderId,
            availability.DisplayName,
            availability.IsConfigured ? "configured" : "not configured",
            string.Join(',', availability.Categories),
            availability.Feed);
    }

    if (!registry.Availability.Any(availability => availability.IsConfigured))
    {
        app.Logger.LogWarning(
            "No connector is configured: market, financial, news and macro collection will stay dark until a provider key is supplied");
    }
}

app.Run();

/// <summary>Marker type used by integration tests to boot the Web API host.</summary>
public partial class Program;


