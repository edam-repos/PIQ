# Wave Handoff Record · `WAVE-3.27` — A Tracked Ticker Can Be Refreshed

**Session**: `Stage-3-Wave-3.27` (single wave) · **Date**: 2026-12-05 · **Status**: `DONE`

## Scope

The lead asked "next?" after being told the store holds no reported financial periods and that a refresh was the
recommended next step. This wave makes one tracked ticker's record fillable on request — profile, market snapshot, 90 days of
bars, reported statement periods and segments — through the connectors and the single ingestion path the scheduled jobs use,
because the hosted group runs no scheduler and onboarding reads only the identity and the bars. `DEC-151`. No new table,
migration, package or capability.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0206` | A tracked ticker's statements, bars and snapshot can be refreshed on request | `DONE` |

## What changed

- **`src/PIQ.Application/Opportunities/OpportunityRefreshService.cs`** (new) — `IOpportunityRefreshService` and its
  `OpportunityRefreshResult`: resolves the market-data and financial providers **by capability**, hands every payload to
  `ICanonicalIngestionService` with `JobId = "refresh:{principal}"`, and returns per-source row counts plus the sources that
  were unconfigured or refused. News is deliberately not claimed (not per-symbol).
- **`src/PIQ.Application/ApplicationServiceCollectionExtensions.cs`** — registers the service.
- **`src/PIQ.WebAPI/Endpoints/OpportunityEndpoints.cs`** — `POST /api/opportunities/{id}/refresh` under
  `Opportunity.Update`; 200 with the counts, 404 for an unknown id.
- **`src/PIQ.Client.Shared/OpportunityContracts.cs`**, **`PiqApiClient.cs`** — `OpportunityRefresh` and
  `RefreshOpportunityAsync` (POST, no body, both credentials).
- **`src/PIQ.Client.Wasm/Pages/OpportunityDetail.razor`** — **Refresh this ticker** in the detail header for a principal
  holding `Opportunity.Update`, with a note that reports what each source wrote and what was not covered, and the platform's
  refusal as its reason; one diagnostics group per action.
- **`tests/PIQ.UnitTests/Client/OpportunityRefreshTests.cs`** (new) — **3 facts**: the POST with both credentials and no body,
  the unsigned refusal, the page's gated control and its note.
- **`tests/PIQ.IntegrationTests/Opportunities/OpportunityRefreshRouteTests.cs`** (new) — **3 facts**: 401, 403 and 404 without
  a network call.
- **`tools/Invoke-ClientRenderCheck.ps1`** — a `detail-refresh` route whose assertion follows the identity: the control as
  `pm`, its absence as `analyst`.
- **`compose.hosted.yaml`** — forwards `SEC_USER_AGENT` (empty by default) so an operator can enable the statement provider
  without editing the compose file.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.28`.
- **Documentation** — `DEC-151`, the `WAVE-3.27` section and master row, this record, the validation section, the two
  discoveries (`WI-0207`, `WI-0208`) and the handoff.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **769 passed / 0 failed** (766 + 3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **168 passed / 0 failed** (165 + 3) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 101 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 78 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.28`, `sha256:4231cbef…`, **158 174 698 B**, **350 files** |

**Host probe, recorded:** a `pm` refresh of MSFT answered **200** with `profileRows = 1`, `barRows = 5`, and two refusals —
Yahoo's v7 quote endpoint answered **401** for the market snapshot, and *"No financial-statement provider is configured on
this host"* because `.env` carries no `SEC_USER_AGENT`. The bars and the profile were written; the refusals name what the
deployment lacks.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.27`.

## Residual

- **The financial half is configuration** (`WI-0207`): set `SEC_USER_AGENT` to an operator's contact identity and re-run a
  refresh. Compose now forwards the key; the connector is already registered.
- **The market snapshot is refused by the provider** (`WI-0208`): Yahoo's v7 quote endpoint answers 401; a crumb/cookie flow
  or another provider is the fix.
- **News is not per-symbol** and is not claimed by the refresh.
- **A refresh writes through ingestion only**, so a second run of an unchanged payload writes nothing.

## Next

No wave is defined ahead. Candidates: `WI-0207` (configure the statement provider), `WI-0208` (a working quote source),
`WI-0136` (bulk historical EOD), and the purge (`WI-0196`, `PROPOSED`, `DEC-152`, seed
`docs/handoff/Wave-3-28-Kickoff.md`). A next session needs its own Level-1 decision.
