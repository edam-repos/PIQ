using System.Text.Json.Serialization;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Domain.Search;
using PIQ.Infrastructure.Catalog;
using PIQ.Infrastructure.Configuration;
using PIQ.Infrastructure.Persistence;
using PIQ.Infrastructure.Search;
using PIQ.WebAPI.Contracts;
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

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// Enums travel as names over the wire so capability and agent-role vocabularies stay readable.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Security Connector Framework: Default Security Provider, JWT bearer authentication for Entra ID and
// local development issuers, and one capability-based authorization policy per platform capability.
builder.Services.AddPiqSecurity(builder.Configuration);

// Relational system of record: EF Core 10 with the canonical opportunity mappings.
builder.Services.AddPiqSqlServerPersistence(builder.Configuration);

// Search & metadata engine: PostgreSQL tsvector full-text search and JSONB event payloads.
builder.Services.AddPiqPostgreSqlSearch(builder.Configuration);

// Unstructured content catalog: filings, transcripts and research reports via Edam.Data.Catalog.
builder.Services.AddPiqContentCatalog(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();

// Application token validation must precede authentication so no caller reaches identity resolution or
// business functions without a valid platform credential (PIQ 06, §3.1).
app.UseRouting();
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

var opportunities = app.MapGroup("/api/opportunities").WithTags("Opportunities");

opportunities.MapGet("/", () => Results.Ok(new OpportunityCollectionResponse(
        Array.Empty<OpportunitySummary>(),
        "The canonical opportunity repository is delivered in WAVE-1.3; no opportunities are provisioned yet.")))
    .RequireAuthorization(PiqCapabilities.OpportunityRead)
    .WithName("ListOpportunities")
    .WithSummary("Lists canonical opportunities. Requires the Opportunity.Read capability.");

var thesis = app.MapGroup("/api/thesis").WithTags("Thesis");

thesis.MapGet("/{opportunityId:guid}", (Guid opportunityId) => Results.Problem(
        title: "Thesis not found",
        detail: $"No investment thesis is recorded for opportunity '{opportunityId}'. The thesis engine is delivered in WAVE-1.3.",
        statusCode: StatusCodes.Status404NotFound))
    .RequireAuthorization(PiqCapabilities.ThesisRead)
    .WithName("GetThesis")
    .WithSummary("Reads the living investment thesis for an opportunity. Requires the Thesis.Read capability.");

thesis.MapPost("/", (ThesisUpdateRequest request) => Results.Problem(
        title: "Thesis engine not implemented",
        detail: "Thesis lifecycle management is delivered in WAVE-1.3. Authorization for Thesis.Modify was evaluated before this response.",
        statusCode: StatusCodes.Status501NotImplemented))
    .RequireAuthorization(PiqCapabilities.ThesisModify)
    .WithName("UpdateThesis")
    .WithSummary("Submits a thesis change. Requires the Thesis.Modify capability.");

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

app.MapPost("/api/agents/execute", (AgentExecutionRequest request) => Results.Problem(        title: "Agent engine not implemented",
        detail: "Microsoft Agent Framework orchestration is delivered in WAVE-1.5. Authorization for Agent.Execute was evaluated before this response.",
        statusCode: StatusCodes.Status501NotImplemented))
    .RequireAuthorization(PiqCapabilities.AgentExecute)
    .WithTags("Agents")
    .WithName("ExecuteAgent")
    .WithSummary("Invokes a PIQ agent. Requires the Agent.Execute capability.");

app.Run();

/// <summary>Request body for thesis changes (placeholder until the thesis engine lands in WAVE-1.3).</summary>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="ThesisStatement">Proposed thesis statement.</param>
public sealed record ThesisUpdateRequest(Guid OpportunityId, string ThesisStatement);

/// <summary>Request body for agent execution (placeholder until the agent engine lands in WAVE-1.5).</summary>
/// <param name="AgentRole">Agent role to invoke.</param>
/// <param name="Objective">Analytical objective handed to the agent.</param>
public sealed record AgentExecutionRequest(PiqAgentRole AgentRole, string Objective);

/// <summary>Marker type used by integration tests to boot the Web API host.</summary>
public partial class Program;
