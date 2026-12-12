using PIQ.Domain.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PIQ.Client.Shared;

/// <summary>
/// The JSON dialect the API speaks, reproduced for the client. Enums travel as names over the wire
/// (<c>JsonStringEnumConverter</c> in the API's <c>Program.cs</c>), so the client reads them the same way or every
/// value lands on the default member and every filter silently selects nothing (WAVE-1.6 constraint 3).
/// </summary>
public static class PiqClientJson
{
    /// <summary>Options for every response the client deserializes.</summary>
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        // JsonSerializerDefaults.Web gives the camelCase property names and case-insensitive matching the API
        // produces; the enum converter is what makes "Monitored" a ThesisLifecycleState rather than a zero. Integers
        // are refused on purpose: the API serializes names, so a number here means the dialect drifted, and defaulting
        // it to the member at index N would be a silently wrong lifecycle state.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        return options;
    }
}

/// <summary>
/// One page of canonical opportunities, exactly as <c>GET /api/opportunities</c> returns it. The client binds this
/// shape and renders it; it never re-derives a count or a score (<c>DEC-035</c>, <c>DEC-042</c>).
/// </summary>
/// <param name="Items">Summaries in symbol order.</param>
/// <param name="TotalCount">Total opportunities matching the filter, ignoring paging.</param>
/// <param name="Skip">Rows the page started at.</param>
/// <param name="Take">Rows the page asked for.</param>
public sealed record OpportunityPage(
    IReadOnlyList<OpportunitySummary> Items,
    int TotalCount,
    int Skip,
    int Take);

/// <summary>One recorded opportunity as the API projects it.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="CompanyName">Registered company name.</param>
/// <param name="Exchange">Listing exchange.</param>
/// <param name="Sector">Sector classification.</param>
/// <param name="Industry">Industry classification.</param>
/// <param name="IsActive">Whether the market reports the security as currently active and tradable — not whether it is tracked.</param>
/// <param name="Thesis">Summary of the living thesis.</param>
/// <param name="ArchivedAt">When the opportunity was archived; <c>null</c> while it is tracked (<c>WAVE-3.21</c>, <c>DEC-146</c>).</param>
/// <param name="ArchivedBy">The principal that archived it; <c>null</c> while it is tracked.</param>
public sealed record OpportunitySummary(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    string Exchange,
    string Sector,
    string Industry,
    bool IsActive,
    ThesisSummary Thesis,
    DateTimeOffset? ArchivedAt = null,
    string? ArchivedBy = null)
{
    /// <summary>Whether the opportunity is archived: it has left the tracked list and keeps its history.</summary>
    public bool IsArchived => ArchivedAt is not null;
}

/// <summary>What one archive or restore call did, as the API reports it (<c>WAVE-3.21</c>, <c>DEC-146</c>).</summary>
public enum OpportunityArchiveChange
{
    /// <summary>Archived by this call.</summary>
    Archived,

    /// <summary>Already archived; nothing was written.</summary>
    AlreadyArchived,

    /// <summary>Restored by this call.</summary>
    Restored,

    /// <summary>Already tracked; nothing was written.</summary>
    AlreadyTracked,
}

/// <summary>
/// The state <c>POST /api/opportunities/{id}/archive</c> and <c>…/restore</c> answer with. A repeat call is a no-op that
/// reports the current state, so the client renders what the platform now holds rather than guessing.
/// </summary>
/// <param name="Change">What the call did, or found already done.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="ArchivedAt">When it was archived; <c>null</c> when it is tracked.</param>
/// <param name="ArchivedBy">The principal that archived it; <c>null</c> when it is tracked.</param>
public sealed record OpportunityArchiveState(
    OpportunityArchiveChange Change,
    Guid OpportunityId,
    string Symbol,
    DateTimeOffset? ArchivedAt,
    string? ArchivedBy)
{
    /// <summary>Whether the opportunity is archived now.</summary>
    public bool IsArchived => ArchivedAt is not null;
}

/// <summary>
/// The detail payload <c>GET /api/opportunities/{id}</c> answers with (<c>WAVE-3.10</c>). The page renders the summary
/// block; the company, industry, metrics and history blocks are served but not bound yet, and the serializer ignores the
/// members this record does not declare — which is what makes reading the detail safe without mirroring the whole
/// server model.
/// </summary>
/// <param name="Summary">The canonical summary of the opportunity.</param>
public sealed record OpportunityDetail(OpportunitySummary Summary);
/// <summary>
/// The recorded thesis figures, shown as recorded. <see cref="LifecycleState"/> arrives as a name, and every score
/// here is the value the platform stored — the client has no path to compute one (<c>DEC-035</c>).
/// </summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0-100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0-100).</param>
/// <param name="ThesisHealthScore">Whether the recorded assumptions are holding (0-100).</param>
/// <param name="LifecycleState">Current lifecycle state, as a name.</param>
/// <param name="RequiresHumanReview">Whether the last assessment demands a human decision.</param>
/// <param name="AssumptionCount">Assumptions recorded.</param>
/// <param name="RiskCount">Risk factors recorded.</param>
/// <param name="CatalystCount">Catalysts recorded.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last health assessment, when one was recorded.</param>
public sealed record ThesisSummary(
    Guid ThesisId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal ThesisHealthScore,
    ThesisLifecycleState LifecycleState,
    bool RequiresHumanReview,
    int AssumptionCount,
    int RiskCount,
    int CatalystCount,
    DateTime? LastHealthAssessmentAt);

/// <summary>
/// What one refresh wrote for a ticker (<c>WAVE-3.27</c>, <c>DEC-151</c>): the canonical rows each source contributed and the
/// sources that were not configured or were refused. An unconfigured provider is a stated absence, not a failed refresh.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="ProfileRows">Rows the security profile contributed.</param>
/// <param name="StatisticsRows">Rows the market snapshot contributed.</param>
/// <param name="BarRows">Rows the daily series contributed.</param>
/// <param name="StatementRows">Rows the reported statement periods contributed.</param>
/// <param name="SegmentRows">Rows the segment breakdown contributed.</param>
/// <param name="NewsRows">Rows the company news contributed.</param>
/// <param name="Refused">Sources that were not configured or refused, with the reason.</param>
public sealed record OpportunityRefresh(
    Guid OpportunityId,
    string Symbol,
    int ProfileRows,
    int StatisticsRows,
    int BarRows,
    int StatementRows,
    int SegmentRows,
    int NewsRows,
    IReadOnlyList<string> Refused);

/// <summary>
/// One calendar year of a backfill (<c>WAVE-3.28</c>, <c>DEC-152</c>): the window asked for and the rows it wrote, with the
/// provider's reason when it was refused.
/// </summary>
/// <param name="Year">Calendar year.</param>
/// <param name="From">First session requested.</param>
/// <param name="To">Last session requested.</param>
/// <param name="Rows">Rows the year contributed.</param>
/// <param name="Refusal">The provider's reason when the year was refused.</param>
public sealed record BarBackfillYear(int Year, DateOnly From, DateOnly To, int Rows, string? Refusal = null);

/// <summary>What one backfill wrote (<c>DEC-152</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the history belongs to.</param>
/// <param name="Years">Span requested, after clamping.</param>
/// <param name="RowsWritten">Rows written in total.</param>
/// <param name="PerYear">Per-year detail, oldest first.</param>
/// <param name="Refused">One reason per refused year.</param>
public sealed record BarBackfill(
    Guid OpportunityId,
    string Symbol,
    int Years,
    int RowsWritten,
    IReadOnlyList<BarBackfillYear> PerYear,
    IReadOnlyList<string> Refused);

/// <summary>
/// The refresh policy the host runs under (<c>WI-0212</c>, <c>DEC-154</c>): the tier, its day and month ceilings, what is
/// recorded in the current windows and whether one more refresh would be admitted.
/// </summary>
/// <param name="Subscription">Tier in force.</param>
/// <param name="IsDefaulted">Whether the free defaults applied because no tier was configured.</param>
/// <param name="CallsPerDay">Daily ceiling, or zero for unlimited.</param>
/// <param name="CallsPerMonth">Monthly ceiling, or zero for unlimited.</param>
/// <param name="CadenceHours">Cadence a scheduler should use.</param>
/// <param name="DayUsed">Calls recorded today.</param>
/// <param name="DayRemaining">Calls still allowed today, or -1 for unlimited.</param>
/// <param name="MonthUsed">Calls recorded this month.</param>
/// <param name="MonthRemaining">Calls still allowed this month, or -1 for unlimited.</param>
/// <param name="DayRenewsAt">When today's window resets.</param>
/// <param name="MonthRenewsAt">When this month's window resets.</param>
/// <param name="Allowed">Whether one more refresh would be admitted now.</param>
/// <param name="Reason">Why it would not, or <c>null</c>.</param>
public sealed record RefreshPolicyState(
    string Subscription,
    bool IsDefaulted,
    int CallsPerDay,
    int CallsPerMonth,
    double CadenceHours,
    long DayUsed,
    long DayRemaining,
    long MonthUsed,
    long MonthRemaining,
    DateTimeOffset DayRenewsAt,
    DateTimeOffset MonthRenewsAt,
    bool Allowed,
    string? Reason);

/// <summary>
/// What a purge destroyed (<c>WAVE-3.37</c>, <c>WI-0196</c>, <c>DEC-153</c>): the outcome, the ticker and the counts. A refusal
/// carries its reason in <see cref="Outcome"/> so a caller never mistakes "nothing was destroyed" for "purged".
/// </summary>
/// <param name="Outcome">Purged, NotFound or ConfirmationMismatch.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the purge named.</param>
/// <param name="Confirmation">The confirmation typed by the caller.</param>
/// <param name="DocumentsDeleted">Search documents removed.</param>
/// <param name="CatalogArtifactsPurged">Catalog payloads removed.</param>
/// <param name="MemoryRecordsDeleted">Digital-memory records removed.</param>
public sealed record OpportunityPurge(
    string Outcome,
    Guid OpportunityId,
    string? Symbol,
    string? Confirmation,
    int DocumentsDeleted,
    int CatalogArtifactsPurged,
    int MemoryRecordsDeleted);

/// <summary>
/// One raw artifact recorded in the content catalog (<c>WAVE-3.40</c>, <c>WI-0220</c>, <c>DEC-164</c>): what the platform actually
/// fetched, as the viewer lists it.
/// </summary>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File name within the class.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="SizeBytes">Payload size in bytes.</param>
/// <param name="Sha256">SHA-256 of the payload.</param>
/// <param name="StoredAt">Instant the artifact was catalogued.</param>
/// <param name="CatalogPath">Container-relative catalog path.</param>
public sealed record OpportunityArtifact(
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset StoredAt,
    string CatalogPath);

/// <summary>One artifact's bytes and media type, as the viewer previews or downloads them.</summary>
/// <param name="ContentType">Media type the catalog recorded.</param>
/// <param name="Bytes">The payload.</param>
public sealed record OpportunityArtifactContent(string ContentType, byte[] Bytes);

/// <summary>
/// One artifact in the administrator's catalog (<c>WAVE-3.41</c>, <c>WI-0221</c>, <c>DEC-165</c>): the per-opportunity artifact plus the
/// ticker it belongs to, so a cross-opportunity list reads.
/// </summary>
/// <param name="OpportunityId">Opportunity the artifact belongs to.</param>
/// <param name="Symbol">Ticker of that opportunity.</param>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File name within the class.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="SizeBytes">Payload size in bytes.</param>
/// <param name="Sha256">SHA-256 of the payload.</param>
/// <param name="StoredAt">Instant the artifact was catalogued.</param>
/// <param name="CatalogPath">Container-relative catalog path.</param>
public sealed record CatalogArtifact(
    Guid OpportunityId,
    string Symbol,
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset StoredAt,
    string CatalogPath);

/// <summary>What one artifact deletion removed (<c>DEC-165</c>).</summary>
/// <param name="OpportunityId">Opportunity the artifact belonged to.</param>
/// <param name="Symbol">Ticker of that opportunity.</param>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File that was removed.</param>
/// <param name="SizeBytes">Payload size that was removed.</param>
/// <param name="Removed">Whether the catalog confirmed the removal.</param>
public sealed record CatalogArtifactDeletion(
    Guid OpportunityId,
    string Symbol,
    string Category,
    string FileName,
    long SizeBytes,
    bool Removed);

/// <summary>
/// What one filings re-capture wrote (<c>WAVE-3.50</c>, <c>WI-0231</c>): the rows the ingestion accepted for a ticker's filing
/// index, and any step the host could not serve, named rather than swallowed.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker whose filing index was re-captured.</param>
/// <param name="RowsWritten">Filing rows the ingestion accepted.</param>
/// <param name="Refused">Providers or steps the host could not serve.</param>
public sealed record FilingsRefresh(
    Guid OpportunityId,
    string Symbol,
    int RowsWritten,
    IReadOnlyList<string> Refused);
/// <summary>One step of a record fill (<c>WAVE-3.51</c>, <c>WI-0233</c>).</summary>
/// <param name="Name">What the step filled.</param>
/// <param name="Ran">Whether the step wrote anything.</param>
/// <param name="Rows">Rows the step wrote.</param>
/// <param name="Refused">Why the step or one of its sources could not be served.</param>
public sealed record FillStep(
    string Name,
    bool Ran,
    int Rows,
    IReadOnlyList<string> Refused,
    string Decision = "Run",
    int Cost = 0,
    string? Reason = null);

/// <summary>What one fill of a tracked ticker's record did, step by step (<c>WAVE-3.51</c>, <c>WI-0233</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the record belongs to.</param>
/// <param name="Steps">The steps, in the order they ran.</param>
/// <param name="RowsWritten">Rows written across every step.</param>
public sealed record OpportunityFill(
    Guid OpportunityId,
    string Symbol,
    IReadOnlyList<FillStep> Steps,
    int RowsWritten,
    int PlannedCost = 0,
    long BudgetRemaining = 0);

/// <summary>One planned step of a fill (<c>WAVE-3.52</c>, <c>WI-0235</c>).</summary>
/// <param name="Name">What the step would fill.</param>
/// <param name="Cost">Calls the step would spend.</param>
/// <param name="Decision">Run, SkipFresh or Defer.</param>
/// <param name="Reason">Why, when it will not run.</param>
public sealed record FillStepPlan(string Name, int Cost, string Decision, string? Reason);

/// <summary>
/// What a fill would do (<c>WAVE-3.52</c>, <c>WI-0235</c>): the steps it would run, the calls they cost, what it would skip because the
/// record already holds it, and what the budget cannot pay for — read without spending a call.
/// </summary>
/// <param name="Symbol">Ticker the plan belongs to.</param>
/// <param name="BudgetRemaining">Calls the tier still allows.</param>
/// <param name="RenewsAt">When the budget window next opens.</param>
/// <param name="Steps">The steps, in execution order.</param>
public sealed record FillPlan(
    string Symbol,
    long BudgetRemaining,
    DateTimeOffset RenewsAt,
    IReadOnlyList<FillStepPlan> Steps,
    int PlannedCost = 0);
/// <summary>One ticker in the tier-aware fill schedule (<c>WAVE-3.54</c>, <c>WI-0237</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="Need">Why it is this early in the order; higher is filled first.</param>
/// <param name="Plan">The fill plan the ticker would follow.</param>
/// <param name="Decision">Run or Defer.</param>
/// <param name="Reason">Why it is deferred, when it is.</param>
public sealed record FillScheduleEntry(
    Guid OpportunityId,
    string Symbol,
    int Need,
    FillPlan Plan,
    string Decision,
    string? Reason);

/// <summary>
/// What a tier-aware fill schedule would do across the tracked tickers (<c>WAVE-3.54</c>, <c>WI-0237</c>): the remaining calls spent in need
/// order, and everything the budget cannot reach named rather than attempted.
/// </summary>
/// <param name="Entries">The tickers, in the order they were considered.</param>
/// <param name="PlannedCost">Calls the schedule will spend.</param>
/// <param name="BudgetRemaining">Calls the tier still allowed when the schedule was made.</param>
/// <param name="RenewsAt">When the binding budget window next opens.</param>
public sealed record FillSchedule(
    IReadOnlyList<FillScheduleEntry> Entries,
    int PlannedCost,
    long BudgetRemaining,
    DateTimeOffset RenewsAt);

/// <summary>One ticker a scheduled run filled.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="Rows">Rows written.</param>
/// <param name="Refused">What the sources refused.</param>
public sealed record FillScheduleRun(Guid OpportunityId, string Symbol, int Rows, IReadOnlyList<string> Refused);

/// <summary>What one scheduled fill run did.</summary>
/// <param name="Schedule">The schedule it executed.</param>
/// <param name="Runs">What each filled ticker wrote.</param>
/// <param name="RowsWritten">Rows written across the run.</param>
public sealed record FillScheduleReport(
    FillSchedule Schedule,
    IReadOnlyList<FillScheduleRun> Runs,
    int RowsWritten);