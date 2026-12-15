using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.Domain.Models;

namespace PIQ.Client.Shared;

/// <summary>Headers the platform's gateway reads. Mirrors the API's constants; the wire, not the assembly, is shared.</summary>
public static class PiqClientHeaders
{
    /// <summary>Platform application token header (<c>PIQ 06</c> §3.1).</summary>
    public const string ApplicationToken = "X-PIQ-Application-Token";
}

/// <summary>
/// The client's only path to the platform. It binds the recorded read models, turns every failure into a value with
/// a reason, and carries both credentials the gateway requires: the application token and the bearer token issued at
/// sign-in. Nothing here computes an analytic number — the payload is rendered as received (<c>DEC-035</c>).
/// </summary>
public sealed class PiqApiClient
{
    private readonly HttpClient _http;
    private readonly PiqCredentials _credentials;
    private readonly PiqDiagnostics _diagnostics;

    /// <summary>Creates the client.</summary>
    /// <param name="http">HTTP client whose base address is the API's origin.</param>
    /// <param name="credentials">Credentials for the current tab.</param>
    /// <param name="diagnostics">Sink every failed call is reported to (WAVE-3.10).</param>
    public PiqApiClient(HttpClient http, PiqCredentials credentials, PiqDiagnostics diagnostics)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(credentials);

        _http = http;
        _credentials = credentials;
        _diagnostics = diagnostics;
    }

    /// <summary>
    /// Exchanges typed credentials for a bearer token at <c>POST /api/security/development-token</c>. The credentials
    /// are typed at sign-in and never compiled into the bundle; production signs in through Entra ID.
    /// </summary>
    /// <param name="applicationToken">Platform application token, typed by the developer.</param>
    /// <param name="userName">Local user name.</param>
    /// <param name="password">Local user password.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The signed-in principal, or the reason sign-in failed.</returns>
    public async Task<PiqResult<SignedInPrincipal>> SignInAsync(
        string applicationToken,
        string userName,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(applicationToken))
        {
            return PiqResult<SignedInPrincipal>.Failure(0, "Enter the platform application token; it is not stored in this client.");
        }

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return PiqResult<SignedInPrincipal>.Failure(0, "Enter a user name and password.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/security/development-token");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, applicationToken);
        request.Content = JsonContent.Create(
            new DevelopmentTokenRequest(userName, password),
            options: PiqClientJson.Options);

        return await SendAsync<DevelopmentTokenBody, SignedInPrincipal>(
                request,
                (int statusCode, DevelopmentTokenBody body) =>
                {
                    // The session outlives the tab (WAVE-3.8): the expiry is the platform's own `expiresIn`, so the
                    // client and the server agree on when to ask again rather than guessing.
                    _credentials.Remember(
                        applicationToken,
                        body.AccessToken,
                        body.Name,
                        body.Capabilities ?? Array.Empty<string>(),
                        body.ExpiresIn > 0 ? DateTimeOffset.UtcNow.AddSeconds(body.ExpiresIn) : null);

                    return PiqResult<SignedInPrincipal>.Success(
                        new SignedInPrincipal(body.Name, body.PrincipalType, body.Capabilities ?? Array.Empty<string>()),
                        statusCode);
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Reads one page of canonical opportunities, exactly as the API recorded them.</summary>
    /// <param name="skip">Rows to skip.</param>
    /// <param name="take">Rows to ask for.</param>
    /// <param name="includeArchived">Whether archived tickers are included (<c>WAVE-3.21</c>, <c>DEC-146</c>).</param>
    /// <param name="groupId">Restricts the page to one group's tickers (<c>WAVE-4.16</c>, <c>WI-0272</c>).</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The page, or the reason it could not be read.</returns>
    public Task<PiqResult<OpportunityPage>> GetOpportunitiesAsync(
        int skip = 0,
        int take = 50,
        bool includeArchived = false,
        Guid? groupId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        // The flag is only sent when it is true, so the ordinary read stays the ordinary route.
        var path = $"api/opportunities?skip={skip}&take={take}"
                   + (includeArchived ? "&includeArchived=true" : string.Empty)
                   + (groupId is { } scoped ? $"&groupId={scoped}" : string.Empty)
                   + (string.IsNullOrWhiteSpace(search)
                       ? string.Empty
                       : $"&search={Uri.EscapeDataString(search.Trim())}");

        return SendSignedInAsync<OpportunityPage>(path, cancellationToken);
    }

    /// <summary>
    /// Starts tracking a ticker (<c>WAVE-3.19</c>, <c>DEC-144</c>): the one write this client performs. The route resolves
    /// the symbol through the configured market-data provider and records it through the single ingestion path; a
    /// duplicate, a refusal or a host with no provider arrives as the platform's problem detail.
    /// </summary>
    /// <param name="symbol">Ticker to track.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The tracked opportunity, or the platform's reason.</returns>
    public async Task<PiqResult<OnboardedOpportunity>> AddOpportunityAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OnboardedOpportunity>.Failure(0, "Not signed in. Sign in to track a ticker.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/opportunities");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);
        request.Content = JsonContent.Create(new OnboardOpportunityRequest(symbol), options: PiqClientJson.Options);

        return await SendAsync<OnboardedOpportunity, OnboardedOpportunity>(
                request,
                (statusCode, body) => PiqResult<OnboardedOpportunity>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Archives a tracked ticker (<c>WAVE-3.21</c>, <c>DEC-146</c>): it leaves the list and stops being polled, and its
    /// recorded history stays readable. The client's second write, and the reversible "remove" — nothing is deleted.
    /// A repeat call is a no-op that reports the state the platform already holds.
    /// </summary>
    /// <param name="opportunityId">The opportunity to archive.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The archive state, or the platform's reason.</returns>
    public Task<PiqResult<OpportunityArchiveState>> ArchiveOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendLifecycleAsync($"api/opportunities/{opportunityId}/archive", cancellationToken);

    /// <summary>
    /// Restores an archived ticker (<c>WAVE-3.21</c>, <c>DEC-146</c>): it returns to the list and is polled again, with the
    /// same identifier and its history intact. A repeat call is a no-op.
    /// </summary>
    /// <param name="opportunityId">The opportunity to restore.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The archive state, or the platform's reason.</returns>
    public Task<PiqResult<OpportunityArchiveState>> RestoreOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendLifecycleAsync($"api/opportunities/{opportunityId}/restore", cancellationToken);

    /// <summary>
    /// Fills a tracked ticker''s record (<c>WAVE-3.27</c>, <c>DEC-151</c>): posts to
    /// <c>POST /api/opportunities/{id}/refresh</c>, which reads the profile, the market snapshot, 90 days of bars and the
    /// reported statements and segments through the single ingestion path and answers per-source counts. An unconfigured
    /// provider is reported in <see cref="OpportunityRefresh.Refused"/> rather than failing the refresh.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker to refresh.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What was written, or the platform's reason.</returns>
    public async Task<PiqResult<OpportunityRefresh>> RefreshOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunityRefresh>.Failure(0, "Not signed in. Sign in to refresh a ticker.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/opportunities/{opportunityId}/refresh");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<OpportunityRefresh, OpportunityRefresh>(
                request,
                (statusCode, body) => PiqResult<OpportunityRefresh>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>
    /// Reads the tier-aware fill schedule (<c>WAVE-3.54</c>, <c>WI-0237</c>): the tracked tickers in need order, which fit the remaining
    /// budget, and what is deferred and why — without spending a call.
    /// </summary>
    /// <param name="years">Span of history each fill asks for; five when not chosen.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The schedule, or the platform's reason.</returns>
    public Task<PiqResult<FillSchedule>> GetFillScheduleAsync(
        int years = 5,
        CancellationToken cancellationToken = default,
        Guid? groupId = null) =>
        SendSignedInAsync<FillSchedule>(
            $"api/opportunities/fill/schedule?years={years}" + (groupId is { } scoped ? $"&groupId={scoped}" : string.Empty),
            cancellationToken);

    /// <summary>
    /// Executes the tier-aware fill schedule (<c>WAVE-3.54</c>, <c>WI-0237</c>): fills the tracked tickers the remaining budget reaches, in
    /// need order, and reports each ticker's rows and refusals. Requires <c>Administration.Manage</c>.
    /// </summary>
    /// <param name="years">Span of history each fill asks for; five when not chosen.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What the run did, or the platform's reason.</returns>
    public async Task<PiqResult<FillScheduleReport>> RunFillScheduleAsync(
        int years = 5,
        CancellationToken cancellationToken = default,
        Guid? groupId = null)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<FillScheduleReport>.Failure(0, "Not signed in. Sign in to run the fill schedule.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/opportunities/fill/schedule?years={years}" + (groupId is { } scope ? $"&groupId={scope}" : string.Empty));
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<FillScheduleReport, FillScheduleReport>(
                request,
                (statusCode, body) => PiqResult<FillScheduleReport>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Reads what a fill would do (<c>WAVE-3.52</c>, <c>WI-0235</c>): posts nothing, spends nothing, and answers with the steps, their cost,
    /// what is skipped as fresh and what the tier's budget cannot pay for.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker whose fill is planned.</param>
    /// <param name="years">Span of history to plan for; five when not chosen.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The plan, or the platform's reason.</returns>
    public Task<PiqResult<FillPlan>> GetFillPlanAsync(
        Guid opportunityId,
        int years = 5,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<FillPlan>(
            $"api/opportunities/{opportunityId}/fill/plan?years={years}",
            cancellationToken);

    /// <summary>
    /// Fills whatever a tracked ticker's record is missing (<c>WAVE-3.51</c>, <c>WI-0233</c>): posts to
    /// <c>POST /api/opportunities/{id}/fill?years=N</c>, which runs the refresh, the history backfill and the filing capture and reports
    /// each step and any refusal.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker whose record is filled.</param>
    /// <param name="years">Span of history to backfill; five when not chosen.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The step report, or the platform's reason.</returns>
    public async Task<PiqResult<OpportunityFill>> FillOpportunityAsync(
        Guid opportunityId,
        int years = 5,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunityFill>.Failure(0, "Not signed in. Sign in to fill a record.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/opportunities/{opportunityId}/fill?years={years}");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<OpportunityFill, OpportunityFill>(
                request,
                (statusCode, body) => PiqResult<OpportunityFill>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Records an assessment for one opportunity (<c>WAVE-3.51</c>, <c>WI-0234</c>): posts to
    /// <c>POST /api/opportunities/{id}/metrics/assessments</c>, which computes the composite from the recorded evidence, stores it and
    /// keeps the assessment with its evidence fingerprint. The dashboard reads the stored result afterwards.
    /// </summary>
    /// <param name="opportunityId">The opportunity to assess.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded assessment, or the platform's reason.</returns>
    public async Task<PiqResult<RecordedMetricsAssessment>> AssessAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<RecordedMetricsAssessment>.Failure(0, "Not signed in. Sign in to run an assessment.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/opportunities/{opportunityId}/metrics/assessments");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<RecordedMetricsAssessment, RecordedMetricsAssessment>(
                request,
                (statusCode, body) => PiqResult<RecordedMetricsAssessment>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Re-captures one ticker's filing index (<c>WAVE-3.50</c>, <c>WI-0231</c>): posts to
    /// <c>POST /api/opportunities/{id}/refresh/filings</c>, which reads the last 90 days of filings through the single ingestion
    /// path so a recorded filing states the items it covers and carries its SEC address.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker whose filings are re-captured.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What was written, or the platform's reason.</returns>
    public async Task<PiqResult<FilingsRefresh>> RefreshFilingsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<FilingsRefresh>.Failure(0, "Not signed in. Sign in to re-capture filings.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/opportunities/{opportunityId}/refresh/filings");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<FilingsRefresh, FilingsRefresh>(
                request,
                (statusCode, body) => PiqResult<FilingsRefresh>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Backfills years of daily history for one ticker (<c>WAVE-3.28</c>, <c>DEC-152</c>): posts to
    /// <c>POST /api/opportunities/{id}/backfill?years=N</c>, which reads one calendar year per call through the provider that
    /// declares a backfill capability and answers the rows each year wrote. A refused year is reported, not fatal.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker whose history is read.</param>
    /// <param name="years">Span in years, 1 to 10; five when not chosen.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What was written, or the platform's reason.</returns>
    public async Task<PiqResult<BarBackfill>> BackfillHistoryAsync(
        Guid opportunityId,
        int years,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<BarBackfill>.Failure(0, "Not signed in. Sign in to backfill history.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/opportunities/{opportunityId}/backfill?years={years}");

        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<BarBackfill, BarBackfill>(
                request,
                (statusCode, body) => PiqResult<BarBackfill>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>
    /// Purges one ticker (<c>WAVE-3.37</c>, <c>WI-0196</c>, <c>DEC-153</c>): sends the ticker typed by hand as the confirmation to
    /// <c>DELETE /api/opportunities/{id}?confirm=…</c>. Irreversible; a mismatch is refused by the platform and destroys nothing.
    /// </summary>
    /// <param name="opportunityId">The tracked ticker to destroy.</param>
    /// <param name="confirmation">The ticker typed by hand.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What was destroyed, or the platform's reason.</returns>
    public async Task<PiqResult<OpportunityPurge>> PurgeOpportunityAsync(
        Guid opportunityId,
        string confirmation,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunityPurge>.Failure(0, "Not signed in. Sign in to purge a ticker.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"api/opportunities/{opportunityId}?confirm={Uri.EscapeDataString(confirmation ?? string.Empty)}");

        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<OpportunityPurge, OpportunityPurge>(
                request,
                (statusCode, body) => PiqResult<OpportunityPurge>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>
    /// Lists what the content catalog recorded for one opportunity (<c>WAVE-3.40</c>, <c>DEC-164</c>).
    /// </summary>
    /// <param name="opportunityId">The opportunity whose artifacts are listed.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The artifacts, newest first, or the reason they could not be read.</returns>
    public Task<PiqResult<IReadOnlyList<OpportunityArtifact>>> GetOpportunityArtifactsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<OpportunityArtifact>>(
            $"api/opportunities/{opportunityId}/artifacts",
            cancellationToken);

    /// <summary>
    /// Reads one artifact's bytes (<c>WAVE-3.40</c>, <c>DEC-164</c>): the viewer previews text and downloads the rest. The payload is
    /// capped so a reader cannot pull an unbounded document into the browser by accident.
    /// </summary>
    /// <param name="opportunityId">The opportunity the artifact belongs to.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the class.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The bytes and media type, or the reason they could not be read.</returns>
    public async Task<PiqResult<OpportunityArtifactContent>> GetArtifactAsync(
        Guid opportunityId,
        string category,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        // The largest filing the SEC serves is a few megabytes; the cap keeps a stray document from exhausting the browser, and the
        // server streams the bytes rather than rendering them (DEC-164).
        const int maximumBytes = 25 * 1024 * 1024;

        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunityArtifactContent>.Failure(0, "Not signed in. Sign in to read an artifact.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/opportunities/{opportunityId}/artifacts/{Uri.EscapeDataString(category)}/{Uri.EscapeDataString(fileName)}");

        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var problem = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return PiqResult<OpportunityArtifactContent>.Failure((int)response.StatusCode, ReadProblem(problem));
        }

        var length = response.Content.Headers.ContentLength;

        if (length is > maximumBytes)
        {
            return PiqResult<OpportunityArtifactContent>.Failure(
                (int)response.StatusCode,
                $"The artifact is {length:N0} bytes; the viewer reads at most {maximumBytes:N0}.");
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

        return bytes.Length > maximumBytes
            ? PiqResult<OpportunityArtifactContent>.Failure((int)response.StatusCode, $"The artifact is too large to read.")
            : PiqResult<OpportunityArtifactContent>.Success(
                new OpportunityArtifactContent(response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", bytes),
                (int)response.StatusCode);
    }
    /// <summary>
    /// Lists the catalog across every tracked opportunity (<c>WAVE-3.41</c>, <c>DEC-165</c>): what the platform is holding, with the owning
    /// ticker, newest first. Administrator only on the server; the page offers it only to the capability.
    /// </summary>
    /// <param name="opportunityId">Optional opportunity filter.</param>
    /// <param name="category">Optional artifact-category filter.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The artifacts, or the platform's reason.</returns>
    public Task<PiqResult<IReadOnlyList<CatalogArtifact>>> GetCatalogArtifactsAsync(
        Guid? opportunityId = null,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = new System.Collections.Generic.List<string>();

        if (opportunityId is { } id)
        {
            query.Add($"opportunityId={id}");
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }

        var suffix = query.Count == 0 ? string.Empty : "?" + string.Join("&", query);

        return SendSignedInAsync<IReadOnlyList<CatalogArtifact>>($"api/catalog/artifacts{suffix}", cancellationToken);
    }

    /// <summary>
    /// Deletes one recorded artifact (<c>WAVE-3.41</c>, <c>DEC-165</c>) after the file name is typed as the confirmation; a mismatch
    /// deletes nothing. The whole-record act is the purge.
    /// </summary>
    /// <param name="opportunityId">The opportunity the artifact belongs to.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the class.</param>
    /// <param name="confirmation">The file name typed by hand.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>What was removed, or the platform's reason.</returns>
    public async Task<PiqResult<CatalogArtifactDeletion>> DeleteCatalogArtifactAsync(
        Guid opportunityId,
        string category,
        string fileName,
        string confirmation,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<CatalogArtifactDeletion>.Failure(0, "Not signed in. Sign in to delete an artifact.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"api/opportunities/{opportunityId}/artifacts/{Uri.EscapeDataString(category)}/{Uri.EscapeDataString(fileName)}" +
            $"?confirm={Uri.EscapeDataString(confirmation ?? string.Empty)}");

        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<CatalogArtifactDeletion, CatalogArtifactDeletion>(
                request,
                (statusCode, body) => PiqResult<CatalogArtifactDeletion>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>
    /// Reads which data sources this host can use (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): provider, categories, whether
    /// its configuration is present and the provenance feed. No credential is exposed.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The sources, or the reason they could not be read.</returns>
    public Task<PiqResult<IReadOnlyList<PiqDataSource>>> GetPiqDataSourceAsync(
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<PiqDataSource>>("api/connectors", cancellationToken);
    /// <summary>
    /// Reads the refresh policy this host runs under (<c>WI-0212</c>, <c>DEC-154</c>): the tier, its ceilings, what the current
    /// windows have consumed and whether one more refresh would be admitted.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The policy and its budgets, or the reason they could not be read.</returns>
    public Task<PiqResult<RefreshPolicyState>> GetRefreshPolicyAsync(CancellationToken cancellationToken = default) =>
        SendSignedInAsync<RefreshPolicyState>("api/refresh/policy", cancellationToken);
    /// <summary>Reads one recorded opportunity.</summary>    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The opportunity, or the reason it could not be read.</returns>
    public async Task<PiqResult<OpportunitySummary>> GetOpportunityAsync(        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunitySummary>.Failure(0, "Not signed in. Sign in to read what the platform recorded.");
        }

        // The route answers with the detail envelope; the client renders the summary block, so it reads the envelope and
        // hands back the summary — binding the detail payload as a summary is the deserialization error of WAVE-3.10.
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/opportunities/{opportunityId}");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<OpportunityDetail, OpportunitySummary>(
                request,
                (statusCode, body) => PiqResult<OpportunitySummary>.Success(body.Summary, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Reads the scores an opportunity currently holds and the last assessment that explains them.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded scores and assessment, or the reason they could not be read.</returns>
    public Task<PiqResult<OpportunityMetricsState>> GetMetricsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<OpportunityMetricsState>(
            $"api/opportunities/{opportunityId}/metrics",
            cancellationToken);

    /// <summary>
    /// Reads the live scorecard: the seven sub-scores, the composite and the platform's count of dimensions it could
    /// score. Nothing is recorded by asking.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The scorecard, or the reason it could not be read.</returns>
    public Task<PiqResult<OpportunityScorecard>> GetScorecardAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<OpportunityScorecard>(
            $"api/opportunities/{opportunityId}/metrics/dimensions",
            cancellationToken);

    /// <summary>
    /// Reads the recorded valuation (<c>WAVE-4.7</c>, <c>WI-0252</c>): the latest recorded assessment, the maximum price
    /// derived from it with the last close and the distance, the sensitivity grid derived beside it, and the disclosure — or
    /// the named absence saying why none is recorded. The client binds every number; it derives none.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The valuation read, or the reason it could not be read.</returns>
    public Task<PiqResult<ValuationRead>> GetValuationAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationRead>(
            $"api/opportunities/{opportunityId}/valuation",
            cancellationToken);

    /// <summary>Reads the cross-company valuation board, one row per tracked ticker (<c>WAVE-4.11</c>, <c>WI-0262</c>).</summary>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The board, or the reason it could not be read.</returns>
    /// <summary>Reads the agent turns the engine recorded, newest first (<c>WAVE-6.1</c>, <c>WI-0306</c>).</summary>
    /// <param name="take">How many turns to read.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The turns with their note, or the reason they could not be read.</returns>
    /// <summary>Plans the group-scoped valuation pass without writing anything (<c>WAVE-6.8</c>, <c>WI-0335</c>).</summary>
    /// <param name="groupId">Group to scope to, or <c>null</c> for every tracked ticker.</param>
    /// <param name="includeArchived">Whether archived tickers are included.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The plan, or the reason it could not be read.</returns>
    public Task<PiqResult<ValuationPassPlanModel>> GetValuationPassPlanAsync(
        Guid? groupId,
        bool includeArchived = false,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationPassPlanModel>(
            groupId is { } scoped
                ? $"api/valuation/pass/plan?groupId={scoped}&includeArchived={(includeArchived ? "true" : "false")}"
                : $"api/valuation/pass/plan?includeArchived={(includeArchived ? "true" : "false")}",
            cancellationToken);

    /// <summary>Runs the group-scoped valuation pass and reads its report (<c>WAVE-6.8</c>).</summary>
    /// <param name="groupId">Group to scope to, or <c>null</c> for every tracked ticker.</param>
    /// <param name="includeArchived">Whether archived tickers are included.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The report, or the reason the pass did not run.</returns>
    public Task<PiqResult<ValuationPassReportModel>> RunValuationPassAsync(
        Guid? groupId,
        bool includeArchived = false,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<ValuationPassReportModel>(
            new HttpRequestMessage(HttpMethod.Post, "api/valuation/pass")
            {
                Content = JsonContent.Create(
                    new { groupId, includeArchived },
                    options: PiqClientJson.Options),
            },
            "Sign in to run the valuation pass; the platform records who assessed what.",
            cancellationToken);

    public Task<PiqResult<AgentTurnPage>> GetAgentTurnsAsync(
        int take = 10,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<AgentTurnPage>($"api/agents/turns?take={take}", cancellationToken);

    public Task<PiqResult<ValuationBoardRead>> GetValuationBoardAsync(
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationBoardRead>("api/valuation/board", cancellationToken);

    /// <summary>Reads the latest recorded staged plan, or the named absence (<c>WAVE-4.7</c>).</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The plan read, or the reason it could not be read.</returns>
    public Task<PiqResult<ValuationPlanRead>> GetValuationPlanAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationPlanRead>(
            $"api/opportunities/{opportunityId}/valuation/plan",
            cancellationToken);

    /// <summary>
    /// Reads every input the methods read, each with its provenance or absence (<c>WAVE-4.1</c>), for the panel's provenance
    /// footer.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The inputs read, or the reason it could not be read.</returns>
    public Task<PiqResult<ValuationInputs>> GetValuationInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationInputs>(
            $"api/opportunities/{opportunityId}/valuation/inputs",
            cancellationToken);

    /// <summary>
    /// Reads PIQ 09 §3.5's cup-and-handle detection over the recorded sessions (<c>WAVE-4.10</c>, <c>WI-0260</c>): the state, the
    /// geometry, the projections, the rule set that measured it and the fingerprint of the bars it read — or the named absence.
    /// The client draws the served points and computes nothing (<c>DEC-035</c>).
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The detection, or the reason it could not be read.</returns>
    public Task<PiqResult<CupAndHandleRead>> GetCupAndHandleAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<CupAndHandleRead>(
            $"api/opportunities/{opportunityId}/technical/cup-and-handle",
            cancellationToken);

    /// <summary>Reads the authored assumption set and its version history (<c>WAVE-4.3</c>).</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The set read, or the reason it could not be read.</returns>
    public Task<PiqResult<ValuationAssumptions>> GetValuationAssumptionsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ValuationAssumptions>(
            $"api/opportunities/{opportunityId}/valuation/assumptions",
            cancellationToken);

    /// <summary>
    /// Authors the next version of the analyst's valuation parameters (<c>WAVE-4.7</c>, reusing <c>POST …/valuation/assumptions</c>):
    /// the whole set, because the route records a new version and supersedes the current one. Requires <c>Thesis.Modify</c>; the
    /// platform's refusals — a probability sum that is not one, a blank parameter, a margin outside <c>(0, 1)</c> — arrive as
    /// their own reasons.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="submission">The whole set, as the form holds it.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded set, or the platform's reason.</returns>
    public Task<PiqResult<ValuationAssumptionSet>> SaveValuationAssumptionsAsync(
        Guid opportunityId,
        ValuationAssumptionSubmission submission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(submission);

        return SendSignedInJsonAsync<ValuationAssumptionSet>(
            new HttpRequestMessage(HttpMethod.Post, $"api/opportunities/{opportunityId}/valuation/assumptions")
            {
                Content = JsonContent.Create(submission, options: PiqClientJson.Options),
            },
            "Not signed in. Sign in to author the valuation parameters.",
            cancellationToken);
    }

    /// <summary>Reads the living thesis of an opportunity, with its assumptions, risks, catalysts and assessments.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The thesis, or the reason it could not be read.</returns>
    public Task<PiqResult<RecordedThesis>> GetThesisAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<RecordedThesis>(
            $"api/thesis/{opportunityId}",
            cancellationToken);

    /// <summary>
    /// Authors a thesis (<c>WAVE-3.24</c>, <c>DEC-150</c>): posts the whole document to <c>POST /api/thesis</c>, which
    /// replaces the draft and records a content revision against the principal. The client's third write, through the one
    /// API boundary; a refusal — including the platform's <c>400</c> for an invalid submission — arrives as its reason.
    /// </summary>
    /// <param name="submission">The whole thesis document, usually built by <see cref="ThesisSubmission.From"/>.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The saved thesis as the platform recorded it, or the reason it was refused.</returns>
    public async Task<PiqResult<RecordedThesis>> SaveThesisAsync(
        ThesisSubmission submission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(submission);

        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<RecordedThesis>.Failure(0, "Not signed in. Sign in to author a thesis.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/thesis");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);
        request.Content = JsonContent.Create(submission, options: PiqClientJson.Options);

        return await SendAsync<RecordedThesis, RecordedThesis>(
                request,
                (statusCode, body) => PiqResult<RecordedThesis>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Moves a thesis through its lifecycle (<c>WAVE-3.25</c>, <c>DEC-150</c>): posts the target state the platform reported
    /// as available and the reason it requires, and binds the thesis it answers with. A move the sequence forbids arrives as
    /// the platform's <c>409</c> reason, in the same value shape as every other refusal.
    /// </summary>
    /// <param name="thesisId">Thesis to move.</param>
    /// <param name="targetState">State to move to.</param>
    /// <param name="reason">Why it is moving; the platform records it with the actor.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The thesis as recorded after the move, or the reason it was refused.</returns>
    public async Task<PiqResult<RecordedThesis>> TransitionThesisAsync(
        Guid thesisId,
        ThesisLifecycleState targetState,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<RecordedThesis>.Failure(0, "Not signed in. Sign in to move a thesis.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/thesis/{thesisId}/transitions");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);
        request.Content = JsonContent.Create(
            new ThesisTransitionSubmission(targetState, reason),
            options: PiqClientJson.Options);

        return await SendAsync<RecordedThesis, RecordedThesis>(
                request,
                (statusCode, body) => PiqResult<RecordedThesis>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>
    /// Records the evidence behind one assumption (<c>WAVE-3.26</c>, <c>DEC-150</c>): posts the status, the confidence and
    /// the evaluation date to <c>POST /api/thesis/{thesisId}/assumptions/evidence</c> and binds the thesis it answers with,
    /// so the meters and the review flag follow the recorded rule. The platform refuses an evaluation with no date.
    /// </summary>
    /// <param name="thesisId">Thesis that holds the assumption.</param>
    /// <param name="assumptionId">Assumption the evidence applies to.</param>
    /// <param name="validationStatus">Recorded status the evidence supports.</param>
    /// <param name="confidenceScore">Confidence after the evaluation (0–100).</param>
    /// <param name="evaluatedAt">When the evidence was evaluated.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The thesis as recorded after the evidence, or the reason it was refused.</returns>
    public async Task<PiqResult<RecordedThesis>> RecordAssumptionEvidenceAsync(
        Guid thesisId,
        Guid assumptionId,
        string validationStatus,
        decimal confidenceScore,
        DateTime? evaluatedAt,
        CancellationToken cancellationToken = default)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<RecordedThesis>.Failure(0, "Not signed in. Sign in to record evidence.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/thesis/{thesisId}/assumptions/evidence");
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);
        request.Content = JsonContent.Create(
            new ThesisEvidenceSubmission(assumptionId, validationStatus, confidenceScore, evaluatedAt),
            options: PiqClientJson.Options);

        return await SendAsync<RecordedThesis, RecordedThesis>(
                request,
                (statusCode, body) => PiqResult<RecordedThesis>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Records one expectation against an opportunity (<c>WAVE-3.26</c>, <c>DEC-150</c>): the measure and the value, with
    /// the recorded instant and open status supplied by the platform. A submission that repeats an unresolved expectation
    /// is answered with that row and writes nothing.
    /// </summary>
    /// <param name="opportunityId">Opportunity the expectation is about.</param>
    /// <param name="expectationType">Measure the expectation is about.</param>
    /// <param name="expectedValue">Value expected.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded expectation, or the platform's reason.</returns>
    public Task<PiqResult<RecordedExpectation>> SubmitExpectationAsync(
        Guid opportunityId,
        string expectationType,
        decimal expectedValue,
        CancellationToken cancellationToken = default) =>
        SendPostAsync<ExpectationSubmission, RecordedExpectation>(
            $"api/opportunities/{opportunityId}/expectations",
            new ExpectationSubmission(expectationType, expectedValue),
            "Not signed in. Sign in to record an expectation.",
            cancellationToken);

    /// <summary>
    /// Records what actually happened to one expectation (<c>WAVE-3.26</c>, <c>DEC-150</c>): the realised value, from which
    /// the platform records the variance and the status. A different value on an already-resolved expectation is the
    /// platform's <c>409</c>, shown as its reason.
    /// </summary>
    /// <param name="opportunityId">Opportunity the expectation belongs to.</param>
    /// <param name="expectationId">Expectation being resolved.</param>
    /// <param name="actualValue">Value realised.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded expectation, or the platform's reason.</returns>
    public Task<PiqResult<RecordedExpectation>> RecordExpectationOutcomeAsync(
        Guid opportunityId,
        Guid expectationId,
        decimal actualValue,
        CancellationToken cancellationToken = default) =>
        SendPostAsync<ExpectationOutcome, RecordedExpectation>(
            $"api/opportunities/{opportunityId}/expectations/{expectationId}/outcome",
            new ExpectationOutcome(actualValue),
            "Not signed in. Sign in to record an outcome.",
            cancellationToken);

    /// <summary>
    /// Posts a body to a route and binds the answer, through the one boundary every client write uses
    /// (<c>WAVE-3.26</c>): one credential pair, one refusal shape, one trace line.
    /// </summary>
    /// <typeparam name="TBody">Request body contract.</typeparam>
    /// <typeparam name="TResult">Answer contract, which is also the success value.</typeparam>
    /// <param name="path">The route.</param>
    /// <param name="body">The body to post.</param>
    /// <param name="signedOutReason">What to say when nobody is signed in.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The answer, or the platform's reason.</returns>
    private async Task<PiqResult<TResult>> SendPostAsync<TBody, TResult>(
        string path,
        TBody body,
        string signedOutReason,
        CancellationToken cancellationToken)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<TResult>.Failure(0, signedOutReason);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);
        request.Content = JsonContent.Create(body, options: PiqClientJson.Options);

        return await SendAsync<TResult, TResult>(
                request,
                (statusCode, answer) => PiqResult<TResult>.Success(answer, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }
    /// <summary>Reads the recorded expectations of an opportunity and the latest assessment they supported.</summary>    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The expectation state, or the reason it could not be read.</returns>
    public Task<PiqResult<ExpectationGovernanceState>> GetExpectationsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<ExpectationGovernanceState>(
            $"api/opportunities/{opportunityId}/expectations",
            cancellationToken);

    /// <summary>Reads the recorded event metadata of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to ask for.</param>
    /// <param name="eventType">Restricts the read to one recorded event class, when supplied.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded rows, or the reason they could not be read.</returns>
    public Task<PiqResult<IReadOnlyList<RecordedEventMetadata>>> GetEventMetadataAsync(
        Guid opportunityId,
        int take = 100,
        string? eventType = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"api/events/metadata?opportunityId={opportunityId}&take={take}";

        if (!string.IsNullOrWhiteSpace(eventType))
        {
            path += "&eventType=" + Uri.EscapeDataString(eventType);
        }

        return SendSignedInAsync<IReadOnlyList<RecordedEventMetadata>>(path, cancellationToken);
    }

    /// <summary>Reads the recorded recalibrations of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to ask for.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded recalibrations, or the reason they could not be read.</returns>
    public Task<PiqResult<IReadOnlyList<RecordedRecalibration>>> GetRecalibrationsAsync(
        Guid opportunityId,
        int take = 20,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<RecordedRecalibration>>(
            $"api/opportunities/{opportunityId}/recalibrations?take={take}",
            cancellationToken);

    /// <summary>
    /// Reads the notifications recorded for one opportunity. The filter is the platform's (<c>DEC-067</c>): paging a
    /// global list and discarding other opportunities' rows in the browser would report "none" whenever the window
    /// happened to be full of them.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to ask for.</param>
    /// <param name="unreadOnly">Whether acknowledged notifications are excluded.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded notifications, or the reason they could not be read.</returns>
    public Task<PiqResult<IReadOnlyList<RecordedNotification>>> GetNotificationsAsync(
        Guid opportunityId,
        int take = 20,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<RecordedNotification>>(
            $"api/notifications?opportunityId={opportunityId}&take={take}&unreadOnly={(unreadOnly ? "true" : "false")}",
            cancellationToken);

    /// <summary>
    /// Reads the recorded daily bars of an opportunity (<c>WI-0099</c>): the sessions ingestion stored, oldest first,
    /// limited to the most recent <paramref name="take"/> and reported with the total recorded.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum sessions to ask for.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded series, or the reason it could not be read.</returns>
    public Task<PiqResult<OpportunityBarSeries>> GetBarsAsync(
        Guid opportunityId,
        int take = 250,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<OpportunityBarSeries>(
            $"api/opportunities/{opportunityId}/bars?take={take}",
            cancellationToken);

    /// <summary>
    /// Reads the recorded return attribution of an opportunity (<c>WI-0037</c>): the latest recorded decomposition of
    /// its return and the recorded history behind it. The client charts the platform's percentages and computes none.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum recorded attributions to ask for.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded attribution state, or the reason it could not be read.</returns>
    public Task<PiqResult<PerformanceAttributionState>> GetAttributionAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<PerformanceAttributionState>(
            $"api/opportunities/{opportunityId}/attribution?take={take}",
            cancellationToken);

    /// <summary>
    /// Reads the option contracts recorded against an opportunity (<c>WI-0038</c>): the strikes, expirations, implied
    /// volatilities and Greeks the risk surfaces plot. The platform prices nothing on the way out.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded chain, or the reason it could not be read.</returns>
    public Task<PiqResult<OpportunityOptionChain>> GetOptionChainAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<OpportunityOptionChain>(
            $"api/opportunities/{opportunityId}/option-chain",
            cancellationToken);

    /// <summary>
    /// Searches the Digital Investment Memory (<c>WI-0033</c>, <c>DEC-094</c>) through its PostgreSQL <c>tsvector</c>
    /// index: written-down lessons and the facts the memory indexed. The ranking is the platform's; the client projects
    /// the hits and re-ranks nothing.
    /// </summary>
    /// <param name="query">What to search for, in the route's web-search syntax.</param>
    /// <param name="take">Maximum hits to ask for.</param>
    /// <param name="opportunityId">Restricts the search to one opportunity, when supplied.</param>
    /// <param name="kind">Restricts the search to one recorded kind of memory; indexed documents are then excluded, because a document is not a memory kind.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The ranked hits and the platform's note, or the reason they could not be read.</returns>
    public Task<PiqResult<PiqMemorySearchResponse>> SearchMemoryAsync(
        string query,
        int take = 20,
        Guid? opportunityId = null,
        MemoryRecordKind? kind = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"api/memory/search?q={Uri.EscapeDataString(query ?? string.Empty)}&take={take}";

        if (opportunityId is { } scoped)
        {
            path += "&opportunityId=" + scoped.ToString();
        }

        if (kind is { } recordedKind)
        {
            path += "&kind=" + recordedKind.ToString();
        }

        return SendSignedInAsync<PiqMemorySearchResponse>(path, cancellationToken);
    }

    /// <summary>
    /// Reads one recorded memory record's metadata and evidence fingerprints (<c>DEC-094</c>). The route does not carry
    /// the narrative body, which is recorded and indexed but served by no read (<c>WI-0115</c>).
    /// </summary>
    /// <param name="memoryRecordId">The memory record to read.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The recorded record, or the reason it could not be read.</returns>
    public Task<PiqResult<PiqMemoryRecord>> GetMemoryRecordAsync(
        Guid memoryRecordId,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<PiqMemoryRecord>(
            $"api/memory/records/{memoryRecordId}",
            cancellationToken);

    /// <summary>
    /// Whether the platform still accepts the session this client holds (<c>WAVE-3.8</c>, <c>DEC-128</c>): one call to
    /// the identity route. A network failure is not a refusal — the session is kept, so a restarted API does not sign
    /// the analyst out — while an HTTP refusal ends it.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns><c>true</c> when the session may be kept.</returns>
    public async Task<bool> IsSessionAcceptedAsync(CancellationToken cancellationToken = default)
    {
        var result = await SendSignedInAsync<JsonElement>("api/security/me", cancellationToken).ConfigureAwait(false);

        return result.IsSuccess || result.StatusCode == 0;
    }

    /// <summary>
    /// Posts a lifecycle action (<c>WAVE-3.21</c>, <c>DEC-146</c>): the route carries the identifier and takes no body, so
    /// the request only needs the two credentials every call carries.
    /// </summary>
    /// <param name="path">The lifecycle route.</param>
    /// <param name="cancellationToken">Cancellation token for the call.</param>
    /// <returns>The archive state, or the platform's reason.</returns>
    private async Task<PiqResult<OpportunityArchiveState>> SendLifecycleAsync(
        string path,
        CancellationToken cancellationToken)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<OpportunityArchiveState>.Failure(
                0,
                "Not signed in. Sign in to change what the platform tracks.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<OpportunityArchiveState, OpportunityArchiveState>(
                request,
                (statusCode, body) => PiqResult<OpportunityArchiveState>.Success(body, statusCode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Reads the panel registry (<c>WAVE-4.17</c>, <c>WI-0284</c>): each main panel's recorded state.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The panels that have a recorded state, or the platform's reason.</returns>
    public Task<PiqResult<IReadOnlyList<PanelRegistration>>> GetPanelsAsync(
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<PanelRegistration>>("api/panels", cancellationToken);
    /// <summary>Lists the ticker groups (<c>WAVE-4.16</c>, <c>WI-0273</c>), retired ones only when asked.</summary>
    /// <param name="includeRetired">Whether retired groups are listed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The groups, or the platform's reason.</returns>
    public Task<PiqResult<IReadOnlyList<TickerGroup>>> GetTickerGroupsAsync(
        bool includeRetired = false,
        CancellationToken cancellationToken = default) =>
        SendSignedInAsync<IReadOnlyList<TickerGroup>>(
            $"api/ticker-groups?includeRetired={(includeRetired ? "true" : "false")}",
            cancellationToken);

    /// <summary>Creates a group. Requires <c>Opportunity.Update</c>.</summary>
    /// <param name="name">Name, unique case-insensitively.</param>
    /// <param name="description">What it is for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or the platform's reason.</returns>
    public Task<PiqResult<TickerGroup>> CreateTickerGroupAsync(
        string name,
        string? description,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<TickerGroup>(
            new HttpRequestMessage(HttpMethod.Post, "api/ticker-groups")
            {
                Content = JsonContent.Create(new TickerGroupBody(name, description)),
            },
            "Not signed in. Sign in to manage groups.",
            cancellationToken);

    /// <summary>Adds a tracked ticker to a group. Requires <c>Opportunity.Update</c>.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityId">The ticker to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group after the change, or the platform's reason.</returns>
    public Task<PiqResult<TickerGroup>> AddTickerGroupMemberAsync(
        Guid groupId,
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<TickerGroup>(
            new HttpRequestMessage(HttpMethod.Post, $"api/ticker-groups/{groupId}/members")
            {
                Content = JsonContent.Create(new TickerGroupMemberBody(opportunityId)),
            },
            "Not signed in. Sign in to manage groups.",
            cancellationToken);

    /// <summary>Removes a tracked ticker from a group. Requires <c>Opportunity.Update</c>.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityId">The ticker to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group after the change, or the platform's reason.</returns>
    public Task<PiqResult<TickerGroup>> RemoveTickerGroupMemberAsync(
        Guid groupId,
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<TickerGroup>(
            new HttpRequestMessage(HttpMethod.Delete, $"api/ticker-groups/{groupId}/members/{opportunityId}"),
            "Not signed in. Sign in to manage groups.",
            cancellationToken);

    /// <summary>
    /// Sets a group's membership to exactly this list (<c>WAVE-4.18</c>, <c>WI-0286</c>, <c>DEC-182</c>): the editor's
    /// <b>Save membership</b> sends the staged selection once, and the service adds the missing tickers and removes the extra
    /// ones in one transaction. Requires <c>Opportunity.Update</c>.
    /// </summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityIds">Every ticker the group should hold; an empty list empties it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group after the change, or the platform's reason.</returns>
    public Task<PiqResult<TickerGroup>> SetTickerGroupMembersAsync(
        Guid groupId,
        IReadOnlyList<Guid> opportunityIds,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<TickerGroup>(
            new HttpRequestMessage(HttpMethod.Put, $"api/ticker-groups/{groupId}/members")
            {
                Content = JsonContent.Create(new TickerGroupMembersBody(opportunityIds)),
            },
            "Not signed in. Sign in to manage groups.",
            cancellationToken);

    /// <summary>Moves a group through its lifecycle. Requires <c>Opportunity.Update</c>.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="state"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
    /// <param name="reason">Why, required when retiring.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group after the change, or the platform's reason.</returns>
    public Task<PiqResult<TickerGroup>> SetTickerGroupStateAsync(
        Guid groupId,
        string state,
        string? reason,
        CancellationToken cancellationToken = default) =>
        SendSignedInJsonAsync<TickerGroup>(
            new HttpRequestMessage(HttpMethod.Post, $"api/ticker-groups/{groupId}/state")
            {
                Content = JsonContent.Create(new TickerGroupStateBody(state, reason)),
            },
            "Not signed in. Sign in to manage groups.",
            cancellationToken);

    /// <summary>Sends a signed-in request that carries or expects JSON.</summary>
    private async Task<PiqResult<TResponse>> SendSignedInJsonAsync<TResponse>(
        HttpRequestMessage request,
        string notSignedIn,
        CancellationToken cancellationToken)
    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<TResponse>.Failure(0, notSignedIn);
        }

        using (request)
        {
            request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                _credentials.AccessToken);

            return await SendAsync<TResponse, TResponse>(
                    request,
                    (statusCode, body) => PiqResult<TResponse>.Success(body, statusCode),
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }
    private async Task<PiqResult<T>> SendSignedInAsync<T>(string path, CancellationToken cancellationToken)    {
        if (!_credentials.IsSignedIn || string.IsNullOrWhiteSpace(_credentials.ApplicationToken))
        {
            return PiqResult<T>.Failure(0, "Not signed in. Sign in to read what the platform recorded.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(PiqClientHeaders.ApplicationToken, _credentials.ApplicationToken);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _credentials.AccessToken);

        return await SendAsync<T, T>(request, (statusCode, body) => PiqResult<T>.Success(body, statusCode), cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<PiqResult<TResult>> SendAsync<TBody, TResult>(
        HttpRequestMessage request,
        Func<int, TBody, PiqResult<TResult>> onSuccess,
        CancellationToken cancellationToken)
    {
        // WAVE-3.20 (DEC-145): every call is measured here, at the one boundary, and a successful one records exactly one
        // Info entry at Workflow. A failed call keeps its single warning/error entry and carries the same elapsed time.
        var started = Stopwatch.GetTimestamp();
        HttpResponseMessage response;

        try
        {
            response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            // A browser reports a refused origin as a network error, which is why the CORS decision is a decision
            // about whether the client can reach the API at all (DEC-062). Say so instead of "unknown error".
            _diagnostics.Report(
                PiqDiagnosticSeverity.Error,
                "API",
                $"could not be reached after {ElapsedMilliseconds(started)} ms",
                exception.ToString(),
                RequestLine(request));

            return PiqResult<TResult>.Failure(0, $"The API could not be reached ({exception.Message}). Check that it is running and that this origin is allowed.");
        }

        using (response)
        {
            var status = (int)response.StatusCode;
            var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var elapsed = ElapsedMilliseconds(started);

            if (!response.IsSuccessStatusCode)
            {
                var reason = response.StatusCode == HttpStatusCode.Unauthorized
                    ? "The platform refused the credentials. Sign in again."
                    : ReadProblem(payload);

                _diagnostics.Report(
                    status >= 500 ? PiqDiagnosticSeverity.Error : PiqDiagnosticSeverity.Warning,
                    "API",
                    $"answered {status} in {elapsed} ms",
                    reason,
                    RequestLine(request));

                return PiqResult<TResult>.Failure(status, reason);
            }

            try
            {
                var body = JsonSerializer.Deserialize<TBody>(payload, PiqClientJson.Options);

                if (body is null)
                {
                    _diagnostics.Report(
                        PiqDiagnosticSeverity.Warning,
                        "API",
                        $"answered {status} in {elapsed} ms with no body",
                        null,
                        RequestLine(request));

                    return PiqResult<TResult>.Failure(status, "The platform answered with no body.");
                }

                _diagnostics.Trace("API", $"answered {status} in {elapsed} ms", request: RequestLine(request));

                return onSuccess(status, body);
            }
            catch (JsonException exception)
            {
                _diagnostics.Report(
                    PiqDiagnosticSeverity.Error,
                    "API",
                    $"answered {status} in {elapsed} ms with JSON this client could not read",
                    exception.Message,
                    RequestLine(request));

                return PiqResult<TResult>.Failure(status, $"The platform's answer was not JSON this client understands ({exception.Message}).");
            }
        }
    }

    private static long ElapsedMilliseconds(long started) =>
        (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    /// <summary>
    /// The whole request line a reader needs to recognise the call — method, path and query string, query keys and values
    /// included (<c>WAVE-3.23</c>, <c>DEC-149</c>, superseding <c>DEC-145</c> point 4 for this line). A credential never
    /// travels in a URI: the application token and the bearer token are headers and are never traced.
    /// </summary>
    private static string RequestLine(HttpRequestMessage request) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{request.Method} {request.RequestUri?.PathAndQuery ?? "(unknown path)"}");

    private static string ReadProblem(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return "The platform refused the request without saying why.";
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var title = root.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;
            var detail = root.TryGetProperty("detail", out var detailElement) ? detailElement.GetString() : null;

            return (title, detail) switch
            {
                (null, null) => "The platform refused the request without saying why.",
                (not null, null) => title!,
                (null, not null) => detail!,
                _ => $"{title}: {detail}",
            };
        }
        catch (JsonException)
        {
            return "The platform refused the request with a body this client could not read.";
        }
    }

    /// <summary>Request body for development token issuance, matching the API's contract.</summary>
    private sealed record DevelopmentTokenRequest(string UserName, string Password);

    /// <summary>Response body of development token issuance, matching the API's contract.</summary>
    private sealed record DevelopmentTokenBody(
        string AccessToken,
        string TokenType,
        int ExpiresIn,
        Guid PrincipalId,
        string Name,
        string PrincipalType,
        string TenantId,
        string Subscription,
        string? AgentRole,
        IReadOnlyList<string>? Capabilities);
}

/// <summary>Who the platform says is signed in, and what it granted them.</summary>
/// <param name="Name">Principal name.</param>
/// <param name="PrincipalType">Principal type the platform reported.</param>
/// <param name="Capabilities">Capabilities the platform granted.</param>
public sealed record SignedInPrincipal(
    string Name,
    string PrincipalType,
    IReadOnlyList<string> Capabilities);

