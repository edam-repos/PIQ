# Wave Handoff Record · `WAVE-3.52` — Smart Fill: Plan Inside the Tier

**Session**: `Stage-3-Wave-3.52` · **Date**: 2026-12-08 · **Status**: `DONE`

## The direction

The lead: *"we need to do smart fill meaning that we should look at the subscriptions capabilities and limits and work around those so we don't
get refused on whatever tier we have. plan and execute these smarts."*

## What changed

- **`FillPlanner`** (Application, pure): given the policy decision, the record's state and the clock, it decides per step — **Run**,
  **SkipFresh** or **Defer** — and shrinks the history step to what the budget can pay.
- **`IFillStateReader` / `FillStateReader`**: counts and timestamps from SQL Server (bars, statements, segments, news) and the event store
  (filings' capture time). No provider call.
- **`GET /api/opportunities/{id}/fill/plan`** (`Opportunity.Read`): the plan, readable before acting, spending nothing.
- **`POST …/fill`** executes the plan: only steps marked Run, with the reduced history span; a deferred step is reported with the **binding**
  renewal.
- **The detail note** explains each step (ran with rows / already current / deferred with reason).
- Image `piq/webapi:3.3.71`.

## Probe

| Situation | Plan | Result |
| :--- | :--- | :--- |
| Free tier (0 remaining), AMZN filled and fresh | refresh SkipFresh · filings SkipFresh · history SkipFresh · **planned 0** | fill attempted nothing and returned **no refusal** |
| Free tier, before the freshness rule, missing history | history **Defer** | reason named **2027-01-01** (the month), not the day window |
| Professional (476 remaining) | history **Run**, 5 calls | ran; spent 5 of 5 |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **822 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 130 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 124 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 96 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.71`, `sha256:8e3713d9…` |

## Residual

- **The freshness rule is conservative on depth** (200 sessions a year): it prefers a possibly short history to re-reading a covered window.
- **The month cap still binds** on the Developer tier until 2027-01-01; the plan names it rather than failing.
- **A provider that refuses** (Yahoo's snapshot 429) cannot be bought by a plan.
- **Build marker `3.3.71`** — reload once and compare Settings → About.
- **Nothing else is open.**
