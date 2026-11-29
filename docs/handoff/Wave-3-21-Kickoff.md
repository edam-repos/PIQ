# WAVE-3.21 Kickoff · Archive and Restore a Tracked Ticker

*Seed document for a **new session**: `Session: Stage-3-Wave-3.21` (proposed name — the session chooses its own with its own decision)*
*Prepared 2026-11-29, after `WAVE-3.20` closed · entry work item `WI-0195` (last allocated: `WI-0196`) · **not an authorization***

> **Closed 2026-11-29.** This brief was the seed; the wave is `DONE` and `docs/handoff/Wave-3-21.md` is its closure
> record. The `state` block below is the state at seeding, kept as written.

```
Session: Stage-3-Wave-3.21        single wave
wave range   WAVE-3.21
item range   WI-0195 … WI-0195
seed         docs/handoff/Wave-3-21-Kickoff.md
state        DEFERRED — needs the Level-1 acceptance (or amendment) of DEC-146 before it opens
next item    DEC-146 (proposed), then WI-0195 — archive and restore a tracked ticker
```

This is a seed, not a permission. Every session opens on a **Level-1 decision recorded as a `DEC-`**; `DEC-146` is
**drafted, not accepted**. `WI-0195` is `PROPOSED`.

## 1. Open the session like this

Load, in this order: `AGENTS.md`, `docs/project-specifications.md`, the backlog's post-`WAVE-3.20` section and `WI-0195`,
this brief, then the files it names. Record the session and its wave section **with** its master-table row before the
first edit, and accept or amend `DEC-146` in the same pass. Do not start with the migration.

## 2. Scope

One work item: a ticker can be **archived** (leaves the list, stops being polled, history retained) and **restored**.
The word in the UI is **Archive**, never Delete: this wave deletes nothing.

| WI | Status | Intent |
| :--- | :--- | :--- |
| `WI-0195` | `PROPOSED` | Archive and restore a tracked ticker — two nullable columns, a filtered list, two routes under `Opportunity.Update`, restore-on-re-onboard, ingestion readers skip archived, one client action |
| `WI-0196` | `PROPOSED` | **Out of scope.** Purge: administrator-only, irreversible, cross-store; its own authorization and waves |
| `WI-0112` | `PROPOSED` | **Out of scope.** The thesis write path (the alternative next wave) |

**No package, no new table, no new capability, no security-configuration change, no purge.**

## 3. What already exists — do not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| The aggregate root | `src/PIQ.Domain/Models/OpportunityItem.cs` (scalars + owned profiles + collections), `SecurityIdentity.cs` | `OpportunityItemConfiguration` |
| `IsActive` — the trap | `SecurityIdentity.IsActive` is the **market's** "currently active and tradable"; `CanonicalIngestionService` ORs the provider value into the row (line ~599), so it is not an archive flag | `DEC-146`; `YahooPayloadReader` |
| The unique symbol | `SecurityIdentities.Symbol` unique index in `OpportunityItemConfiguration` — an archived row still owns its ticker | the migration |
| The read contract | `IOpportunityRepository` (`FindByIdAsync`, `FindBySymbolAsync`, `QueryAsync`, `CountAsync`, `GetMarketStatisticsAsync`) — deliberately **read-only** and explicitly not a create path | `OpportunityRepository` |
| The list filter | `OpportunityQueryFilter` (symbol/sector/industry/skip/take) → `OpportunityRepository.Apply` → `OpportunityQueryService.ListAsync` + `CountAsync` | `PiqApiClientTests` |
| The read models | `OpportunitySummaryModel`, `OpportunityDetailModel`, `OpportunityPageModel`; client contracts in `src/PIQ.Client.Shared/OpportunityContracts.cs` | `PiqClientContractTests` |
| The routes | `src/PIQ.WebAPI/Endpoints/OpportunityEndpoints.cs` — list (`Opportunity.Read`), `POST /` onboarding (`Opportunity.Update`), detail, by-symbol, financials | `OpportunityOnboardingRouteTests` |
| The onboarding path | `OpportunityOnboardingService.OnboardAsync` — duplicate check via `FindBySymbolAsync`, then provider → `ICanonicalIngestionService` with `Guid.Empty`; `OnboardingOutcome` + 409 mapping | `DEC-144`, 14 unit + 4 integration facts |
| The jobs that read every row | `TrackedOpportunityReader.ReadSymbolsAsync` (feeds market-data, EOD indexing, news) and `MemoryMaintenanceJob`'s opportunity query, both in `src/PIQ.Application/Scheduling/` | `IngestionScheduling.cs` |
| The client list | `src/PIQ.Client.Wasm/Pages/Opportunities.razor` — table, **Track a new opportunity** form, `LoadAsync` | render route `opportunities` |
| The client boundary | `src/PIQ.Client.Shared/PiqApiClient.cs` — `SendAsync` is the one API path; the client's **only write today** is `AddOpportunityAsync` | `DEC-090` amended by `DEC-144` |
| The diagnostics | `PiqDiagnostics` with the `DEC-145` trace level; failures already reach the panel, so no new reporting surface is needed | `WAVE-3.20` |
| The gates | `tools/Run-PiqTests.ps1`, `tools/Invoke-ClientRenderCheck.ps1` (+ `tools/client-render-check/check.mjs`, now with per-route `storage`), `tools/Invoke-HostedSmokeTest.ps1`, `tools/Verify-SessionSeam.ps1` | `DEC-050`, `DEC-131` |

## 4. Design constraints that bind this wave

1. **Archive is its own fact.** `SecurityIdentity.IsActive` stays the market's tradable flag and is never overloaded;
   the archive state is `Opportunities.ArchivedAt` (`datetimeoffset`, null = tracked) + `ArchivedBy` (principal name).
2. **One migration, no table.** Two nullable columns; the migrated schema stays **36 tables** (the host's 47 includes
   Hangfire's 11).
3. **The unique symbol owns restore.** Archiving keeps the row, so re-onboarding the same symbol **restores** it with the
   same id; it never inserts a second identity.
4. **List and count share one filter.** `Apply` gains `ArchivedAt == null` unless `OpportunityQueryFilter.IncludeArchived`
   is set, so a page and its `TotalCount` cannot disagree.
5. **Reads by id and symbol keep resolving archived rows.** Only the list hides them; the detail shows an archived state
   and its history stays readable. Do not "fix" `FindByIdAsync`/`FindBySymbolAsync` into 404s.
6. **Ingestion stops.** `TrackedOpportunityReader` and `MemoryMaintenanceJob` filter archived rows — that is what makes
   archive mean "stop tracking" rather than "hide".
7. **The write path is explicit.** `IOpportunityRepository` stays read-only; add a small lifecycle write contract (or
   service) for archive/restore rather than quietly widening the read contract.
8. **The client's second write is a decision.** `DEC-090` is amended narrowly for archive/restore only; the client stays
   package-free and gains no storage key.
9. **Capability is `Opportunity.Update`** (pm/admin hold it; analyst does not). Purge would need `Administration.Manage`
   and is out of scope.

## 5. Configuration and secrets

Nothing new. `.env` is unchanged (application token, three development identities, hosted `sa`). The migration and the
hosted store use the existing `PIQ_SQLSERVER_CONNECTION` pattern; no value is committed and no key is added to the bundle.
No package reference changes.

## 6. The decision to take before the first edit (`DEC-146`)

`DEC-146` is drafted in `docs/handoff/decisions-log.md`; accept or amend it, naming:

1. archive as the meaning of "remove" (UI wording **Archive** / **Restore**);
2. `ArchivedAt` + `ArchivedBy`, no new audit table (a lifecycle audit table would be its own migration and decision);
3. `Opportunity.Update` for archive/restore, `Administration.Manage` for the later purge;
4. **re-onboarding an archived symbol: restore** (recommended) vs 409 naming the archived id — the one choice that changes
   the acceptance criteria and the client message;
5. list exclusion by default plus `includeArchived=true`; detail stays readable; `IsActive` untouched;
6. whether archive/restore are idempotent (recommended: 200 with the current state) or 409 on a no-op.

If the decision cannot be taken, stop: the migration is a **Significant** change and this wave does not open without it.

## 7. Environment and verified commands (2026-11-29)

```powershell
docker compose up -d                                   # postgres, catalog-mssql, rabbitmq (integration suite needs it)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings / 0 errors

dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 713 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 158 passed / 0 failed

# The migration (9th): add, inspect, apply. The hosted store is applied by an operator, never at startup.
dotnet ef migrations add WAVE21_OpportunityArchive --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef migrations list --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
$env:PIQ_SQLSERVER_CONNECTION = 'Server=localhost,1435;Database=PIQ_SystemOfRecord;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=True;'
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext

# The image is built in two steps (publish both projects, stage the client, rewrite its address, then build).
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.20
docker compose -f compose.hosted.yaml up -d --force-recreate api   # after bumping compose.hosted.yaml and the script default
pwsh -File tools/Seed-RenderFixture.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1            # 11 routes / 69 assertions (light), exit 0
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark
pwsh -File tools/Invoke-HostedSmokeTest.ps1              # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                  # 7 checks
```

The app is <http://localhost:5100> (the API serves the client, `DEC-124`); sign in with the `.env` application token and
a development identity. The render check needs a browser and the seeded fixture (`SMOKE-ZZ`); exit 2 names a missing
browser.

## 8. Traps that have already bitten

1. **`IsActive` is overwritten.** The ingestion service ORs the provider value into the stored row, so an "archived" flag
   parked there would flip back on the next fetch (`DEC-146`).
2. **The unique symbol index.** Never insert a second row for a symbol; restore the existing one. A duplicate insert is a
   SQL unique violation, not a 409 the UI can explain.
3. **`FindBySymbolAsync` must keep finding archived rows** — that is how onboarding reaches the restore path. Filtering it
   would turn "add it again" into a duplicate-key failure.
4. **List and count share `Apply`.** Filtering one and not the other makes "Showing 3 of 4" on a three-row page.
5. **One reader feeds three jobs.** Changing `TrackedOpportunityReader` is the whole ingestion change; do not edit each
   job separately.
6. **The render fixture is `SMOKE-ZZ`, and the chart routes need it.** Do not leave it archived: archive/restore a
   disposable second fixture row (or guarantee the restore). The driver skips `then.restore` if the action throws, so a
   half-failed route can strand the fixture and break the next run and the dashboard routes.
7. **The migration is the 9th and the schema stays 36 tables.** If `sys.tables` moves, the change is not two columns.
8. **Two image tags, one command.** Bump `compose.hosted.yaml` **and** `tools/Build-PiqImage.ps1`'s default (it was stale
   at `3.3.6` until `WAVE-3.20` fixed it to `3.3.19`); a bare `docker build` is not supported.
9. **`dotnet test` cannot start the VSTest host here**; build Debug first and run `tools/Run-PiqTests.ps1`, reading the
   printed build timestamp (`DEC-050`).
10. **The Event Log provider aborts a local host**; filter it for `dotnet run` (`current-handoff.md` §2).
11. **Fingerprinted assets.** Every client build renames `_framework/*`; hard-refresh or the page 404s.
12. **`DEC-090` is a standing decision.** Amending it for a second write is written into `DEC-090`/the new `DEC-`, not
    implied by the code.

## 9. Definition of Done

`AGENTS.md` §9 and §7's seam list, plus:

* `DEC-146` recorded as accepted/amended **before** the migration; `WI-0195` `DONE` with evidence in the backlog.
* The default list excludes archived rows and its total agrees; `includeArchived=true` includes them.
* An archived ticker is still readable by id and its history is unchanged; restore returns it to the list with the same id.
* `TrackedOpportunityReader` (and `MemoryMaintenanceJob`) exclude archived rows, pinned by a unit fact.
* Re-onboarding an archived symbol follows the decision (restore, or 409 naming the archive) and is tested.
* `analyst` is 403, anonymous 401, unknown id 404; the chosen idempotency case is tested.
* The client gains the row action, the confirmation, a **Show archived** filter — and no new storage key.
* Render check asserts the archive action, the hidden row and the restore; the fixture is left tracked.
* Unit and integration facts recorded as numbers; both themes; smoke; seam 0; image `piq/webapi:3.3.20`.
* No purge, no package, no new table, no new capability.

## 10. First three moves

1. **Record the session and its scope** — accept/amend `DEC-146`, write the `WAVE-3.21` section with its master-table row,
   set `WI-0195` `IN PROGRESS` — before the first edit.
2. **Migration and the read side first** — two columns, `OpportunityQueryFilter.IncludeArchived`, `Apply`, read models,
   repository unit facts — then the archive/restore service and the two routes with their integration facts.
3. **Prove it where it matters** — the scheduler filters, the client action/filter, then the render check archives and
   restores a disposable row and asserts both states; close with the numbers, the closure record and the seam.
