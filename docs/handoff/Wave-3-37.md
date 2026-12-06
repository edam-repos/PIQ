# Wave Handoff Record · `WAVE-3.37` — Purge a Tracked Ticker

**Session**: `Stage-3-Wave-3.37` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`WI-0196` was deferred since 2026-11-29 because it destroys the record the platform exists to keep; the lead accepted `DEC-153` and asked
for it. The wave delivers the administrator's erasure act across the three stores, confirmed by the ticker typed by hand.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0196` | Purge a tracked ticker and its dependent rows (administrator, irreversible) | `DONE` |

## What changed

- **`src/PIQ.Domain/Interfaces/IOpportunityPurgeService.cs`** (new) — the outcome enum, the result (counts) and the contract.
- **`src/PIQ.Infrastructure/Persistence/OpportunityPurgeService.cs`** (new) — loads the opportunity, refuses a mismatch, deletes the
  PostgreSQL documents, purges the catalog payloads, then removes the aggregate (twenty cascade configurations do the children), and
  audits the act with one warning statement naming the actor, the ticker and the counts.
- **`OpportunityEndpoints`** — `DELETE /api/opportunities/{id}?confirm=SYMBOL` under `Administration.Manage`: 200 `Purged`,
  **400** mismatch (nothing destroyed), **404** unknown.
- **Client** — `OpportunityPurge`, `PurgeOpportunityAsync`, `PiqClientCapabilities.AdministrationManage`, and a **Purge this ticker**
  panel that requires the ticker typed, states in words what is destroyed, and leaves the page on success; it is never shown to a
  portfolio manager.
- **Tests** — `OpportunityPurgeTests` (3), `OpportunityPurgeRouteTests` (4, including 400-and-nothing-destroyed against a real record);
  the test host gained an administrator identity for the capability.
- **Image** `piq/webapi:3.3.47`; the render check gained "a portfolio manager is offered archive, never purge".

## Evidence

| Check | Result |
| :--- | :--- |
| Host probe | AAPL onboarded (63 bars) → `DELETE …?confirm=AAPL` as `admin` → **200 `Purged`**, `catalogArtifactsPurged = 2` |
| After the purge | `GET /api/opportunities/{id}` → **404**; **0** rows in `Opportunities`, `TradeBars`, `SecurityIdentities` |
| Wrong confirmation | `?confirm=NOT-THE-TICKER` → **400**, record still **200** |
| Wrong caller | anonymous **401**, `pm` **403**; the panel is absent for `pm` (render assertion) |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **799 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **183 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 107 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 82 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.47`, `sha256:aebdcc67…`, **158 253 428 B** |

## Residual

- **Memory records are not purged** (`WI-0072`): the memory projection may retain summaries of a purged ticker.
- **No undo**: `Purged`, `NotFound` and `ConfirmationMismatch` are distinct, and there is no restore-from-purge.
- **The seed** `docs/handoff/Wave-3-36-Kickoff.md` is now historical: its work item is delivered, and the next wave's seed is
  `docs/handoff/Wave-3-38-Kickoff.md` (none defined).
