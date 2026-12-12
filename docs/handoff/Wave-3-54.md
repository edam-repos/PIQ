# Wave Handoff Record · `WAVE-3.54` — The Tier-Aware Fill Schedule

**Session**: `Stage-3-Wave-3.54` · **Date**: 2026-12-12 · **Status**: `DONE`

## The direction

The lead: *"work on the tier-aware fill schedule"* — spend the day's calls across tickers instead of one at a time.

## What changed

- **`FillSchedulePlanner`** (Application, pure): candidates + policy decision + clock → a schedule. Order is by **need** (no bars → no filings
  → no statements → stale series → short history), with a symbol tie-break; each candidate is planned against the budget **after** the earlier
  tickers spent theirs.
- **`IOpportunityFillScheduleService`**: reads the tracked tickers and their state, allocates, and executes the planned fills through the smart
  fill. The tracked-ticker reader moved to the application registrations so the schedule works with the scheduler off.
- **Routes**: `GET /api/opportunities/fill/schedule` (`Opportunity.Read`), `POST …/fill/schedule` (`Administration.Manage`).
- **UI**: **Tier-aware fill schedule** on the Opportunities page — planned calls, remaining, renewal, runnable/deferred, the first ten entries,
  and the administrator's **Run the fill schedule**.
- Image `piq/webapi:3.3.74`.

## Probe

| Tier | Schedule | Run |
| :--- | :--- | :--- |
| Free (0 remaining) | 7 tickers in need order; **all deferred**; planned **0**; renewal **2027-01-01** | filled **0**, no provider call, **no refusals** |
| Professional (500) | planned **36** (AAPL 7, *SEC PRESS RELEASES* 7, SMOKE-ZZ 7, TSM 7, NVDA 6, AMZN 1, MSFT 1) | filled **7**, wrote **4 001** rows, refusals named per ticker |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **827 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 132 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 126 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 97 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.74`, `sha256:c4a309c1…` |

## Notes and residual

- **A DI failure was found by the deployment, not the suite**: `OpportunityFillScheduleService` could not resolve `ITrackedTickerReader` when
  the scheduler was off; the container crash-looped. Fixed by registering the reader with the application services; the health probe and the
  smoke test then passed.
- **The schedule spent calls on rows that cannot be filled** — the smoke fixture and a news-feed symbol. Recorded as a residual and proposed
  as a follow-up (exclude non-security rows from the schedule), not silently filtered.
- **Tier restored**: the probe ran under `REFRESH_SUBSCRIPTION=Professional`; the free default was restored and the smoke test re-run.
- **Build marker `3.3.74`** — reload once and compare Settings → About.
- **Nothing else is open.**
