# Wave Handoff Record · `WAVE-3.21` — Archive and Restore a Tracked Ticker

**Session**: `Stage-3-Wave-3.21` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead asked to be able to "remove or archive a ticker (symbol)". This wave makes **Archive** the platform's meaning of
remove and leaves **Delete** out of it: an archived ticker leaves the default list and its count, every scheduled ingestion
job stops polling it, its recorded history stays readable by id, and **Restore** brings it back with the same identifier.
One migration adds two nullable columns; there is no new table, no new capability, no package and no purge.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0195` | Archive and restore a tracked ticker (the "remove" that keeps the record) | `DONE` |
| `WI-0196` | Purge a tracked ticker and its dependent rows (administrator, irreversible) | `PROPOSED` — out of scope |

## What changed

- **`src/PIQ.Domain/Models/OpportunityItem.cs`** — `ArchivedAt` (`DateTimeOffset?`, null = tracked) and `ArchivedBy`
  (principal, `ArchivedByMaximumLength` = 128). `IsActive` is untouched and stays the market's tradable flag.
- **`src/PIQ.Domain/Interfaces/OpportunityQueryFilter.cs`** — `IncludeArchived` (default `false`), preserved by
  `Normalized()`.
- **`src/PIQ.Domain/Interfaces/IOpportunityLifecycleRepository.cs`** (new) — the small lifecycle write contract
  (`ArchiveAsync`, `RestoreAsync`) and `OpportunityArchiveRecord`. Separate from the read-only `IOpportunityRepository`, so
  no reader is handed a write (`DEC-146` point 7).
- **`src/PIQ.Infrastructure/Persistence/Configurations/OpportunityItemConfiguration.cs`** — the two columns, the principal
  bounded at 128; no index and no table.
- **`src/PIQ.Infrastructure/Persistence/Repositories/OpportunityRepository.cs`** — `Apply` excludes `ArchivedAt is not null`
  unless the filter asks, in the one place `QueryAsync` and `CountAsync` share.
- **`src/PIQ.Infrastructure/Persistence/Repositories/OpportunityLifecycleRepository.cs`** (new) — loads the tracked
  aggregate, so "already archived / already tracked" and the write happen in one unit of work; a repeat call writes nothing.
- **`src/PIQ.Infrastructure/Persistence/Migrations/20261129201125_WAVE21_OpportunityArchive.cs`** (new, with its designer) —
  the **9th** migration: two nullable columns on `Opportunities`, nothing else.
- **`src/PIQ.Application/Opportunities/OpportunityReadModels.cs`**, **`OpportunityQueryService.cs`** — the summary carries
  `ArchivedAt`/`ArchivedBy` and `IsArchived`; the `IsActive` doc now says what it is (the market's fact).
- **`src/PIQ.Application/Opportunities/OpportunityLifecycleService.cs`** (new) — the vocabulary and the clock:
  `Archived`/`AlreadyArchived`/`Restored`/`AlreadyTracked`, with `Changed`; `null` for an unknown id, which the routes turn
  into 404.
- **`src/PIQ.Application/Opportunities/OpportunityOnboardingService.cs`** — a symbol that exists but is archived is
  **restored** (`OnboardingOutcome.Restored`, 200) through the lifecycle write; no provider call and no canonical write.
- **`src/PIQ.Application/Scheduling/TrackedOpportunities.cs`** (new) — the one definition of "tracked", applied by
  **`IngestionScheduling.cs`** (`TrackedOpportunityReader`) and **`MemoryMaintenanceJob.cs`**, so archive means "stop
  tracking" rather than "hide".
- **`src/PIQ.WebAPI/Endpoints/OpportunityEndpoints.cs`** — the list takes `includeArchived`; `POST
  /api/opportunities/{id}/archive` and `…/restore` under `Opportunity.Update`, idempotent 200 with the state and 404 for an
  unknown id; onboarding answers 200 for `Restored`; one `Actor`/`OpportunityNotFound` helper.
- **`src/PIQ.Client.Shared/OpportunityContracts.cs`** — the summary's archive fields and `IsArchived`;
  `OpportunityArchiveState` and `OpportunityArchiveChange` for the wire.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `GetOpportunitiesAsync(…, includeArchived)` (the flag is sent only when
  asked), `ArchiveOpportunityAsync`, `RestoreOpportunityAsync`, and one `SendLifecycleAsync` that carries both credentials.
  The client's **second** write; `DEC-090`'s amendment paragraph records both.
- **`src/PIQ.Client.Wasm/Pages/Opportunities.razor`** — the **Show archived** filter, a per-row **Archive**/**Restore**
  action with a named confirmation (the consequence is spelled out, never one click alone), an **Archive state** tag, and
  `data-symbol`/`data-archived` hooks for the render check. No new storage key.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the toolbar, the inline filter and the muted archived row.
- **Tests** — `tests/PIQ.UnitTests/Client/OpportunityArchiveTests.cs` (new, **14 facts**),
  `tests/PIQ.UnitTests/Scheduling/TrackedOpportunitiesTests.cs` (new, **3 facts**),
  `tests/PIQ.IntegrationTests/Opportunities/OpportunityArchiveRouteTests.cs` (new, **7 facts**).
- **`tools/Invoke-ClientRenderCheck.ps1`** — two archive routes (`opportunities-archive`, `opportunities-restored`), a
  fixture repair before and after the run so an interrupted check cannot strand `SMOKE-ZZ` archived, and an identity-aware
  banner assertion (the archive routes need `Opportunity.Update`, so a run as `analyst` names the absence and skips them).
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.20`.
- **Documentation** — `DEC-146` accepted (points 4 and 9 settled), the `WAVE-3.21` backlog section with its master-table
  row, `DEC-090`'s amendment paragraph, this record, the validation section and the next seed.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **730 passed / 0 failed** (713 + 17) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (158 + 7) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 80 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 80 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0 — archive routes skipped by name for the analyst |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Migration | `20261129201125_WAVE21_OpportunityArchive` — the **9th**; migrated schema **36** tables (host **47** = 36 + Hangfire's 11); hosted store **36 / 9**, **0** archived rows |
| Image | `piq/webapi:3.3.20`, `sha256:8c9ff325…`, **158 100 211 B**, **350 files** |

**Render evidence, in the recorded output:** the `opportunities-archive` route finds the fixture row tracked, offers
**Archive** and **0** controls saying Delete, clicks Archive, confirms, and waits until the row is gone; it asserts the row
left the list, the note reads "is archived … nothing was deleted", and the ordinary read did not ask for archived rows; its
restore step turns **Show archived** on, waits for `data-archived="true"`, clicks **Restore**, confirms, and waits until
the row is tracked with the filter off. `opportunities-restored` re-reads the page: present, **Tracked**, Archive offered,
Restore gone.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.21`.

## Residual

- **Archive is not erasure.** The row and its dependent history stay, and so do its PostgreSQL documents; only polling and
  reindexing stop. Purging the record is `WI-0196`, destructive, administrator-only and unauthorized.
- **No archive history.** `ArchivedAt`/`ArchivedBy` describe the current state; a repeat archive does not rewrite them and
  no lifecycle audit table exists (`DEC-146` point 2).
- **Restore does not backfill.** The next scheduled run resumes polling; the restore call itself fetches nothing.
- **The two routes are `Opportunity.Update`** — `pm` and `admin`. An `analyst` sees the control a `pm` would use and gets a
  403 with the platform's reason; the render check skips the archive routes for that identity rather than pretending.
- **A `Show archived` read is a query flag**, not a stored preference: there is no new browser key.
- **No purge, no package, no new table, no new capability, no security-configuration change.**

## Next

No wave is defined ahead: `WI-0196` (purge) is `PROPOSED`, destructive and needs its own Level-1 `DEC-`
(seed: `docs/handoff/Wave-3-24-Kickoff.md`); `WI-0112` (the thesis write path) remains the recommended non-destructive
alternative.
