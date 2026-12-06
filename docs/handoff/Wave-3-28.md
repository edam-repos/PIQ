# Wave Handoff Record · `WAVE-3.28` — Bulk History Through the Provider Already Held

**Session**: `Stage-3-Wave-3.28` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`WI-0136` was written as a procurement: "10+ years of EOD needs a dataset the platform does not procure". The connector the
platform already runs declares a **backfill** capability, so the wave bought no vendor and added no licence: it reads history
from the provider that declares the capability, one calendar year per request, through the single ingestion path. `DEC-152`.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0136` | A tracked ticker's history can be backfilled, year by year | `DONE` |

## What changed

- **`src/PIQ.Application/Opportunities/BarBackfillService.cs`** (new) — `IBarBackfillService`, `BarBackfillResult`,
  `BarBackfillYear`, and `Windows(today, years)`: calendar-year windows ending at the session date, span clamped 1–10
  (default 5). The provider is resolved by `ProviderCapability.Backfill` (then `Adjusted`); each year is one
  `GetDailyBarsAsync` and one `IngestAsync` with `JobId = "backfill:{principal}"`; a refusal is recorded against its year.
- **`ApplicationServiceCollectionExtensions`** — registers the service.
- **`OpportunityEndpoints`** — `POST /api/opportunities/{id}/backfill?years=N` under `Opportunity.Update`; **400** outside
  1–10, **404** unknown, **401/403** to the wrong caller.
- **`PiqApiClient` / `OpportunityContracts`** — `BackfillHistoryAsync` and `BarBackfill`/`BarBackfillYear`.
- **`Pages/OpportunityDetail.razor`** — a year selector and **Backfill history** beside **Refresh this ticker**, gated on
  `Opportunity.Update`, reporting the per-year rows and naming refused years; one diagnostics group per action.
- **Tests** — `BarBackfillTests` (4: windows, clamp, the client POST and the page's gated control), `BarBackfillRouteTests`
  (4: 401/403/404/400); the render check's detail route asserts the control by identity.
- **`compose.hosted.yaml` / `tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.35`.
- **Documentation** — `DEC-152`, the `WAVE-3.28` section and master row, this record, the validation section, the kickoff of the
  purge seed moved to `WAVE-3.29`/`DEC-153`, and the handoff.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **782 passed / 0 failed** (778 + 4) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **174 passed / 0 failed** (170 + 4) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 105 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 81 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.35`, `sha256:d2cd7f6a…`, **158 199 601 B** |

**Host probe:** `pm` backfilled MSFT for five years: **200**, `rowsWritten = 1168` — 2022: 251, 2023: 250, 2024: 252,
2025: 250, 2026: 165 — with no refusal, taking the store from 68 to **1236** bars.

## Residual

- **The provider sets the horizon**: a year it will not serve is reported, not assumed.
- **No coverage bookmark**: the rows are the record.
- **Bars only**: statements, segments and the snapshot stay with the refresh (`DEC-151`).
- **`WI-0212`** (cadence and budget by subscription, `PROPOSED`) is the follow-on: a backfill is the act a free-tier budget
  must bound, and a ten-year request is ten provider calls.
- **The purge** (`WI-0196`, `PROPOSED`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-35-Kickoff.md`.
