# Wave Handoff Record · `WAVE-3.55` — The Schedule Should Not Pay for What Cannot Be Filled

**Session**: `Stage-3-Wave-3.55` · **Date**: 2026-12-12 · **Status**: `DONE`

## The direction

The lead: *"I agree work on WI-0238 now"* — the tier-aware schedule must not spend calls on rows that are not fillable securities.

## What changed

- **`FillDataState.IneligibleReason`** and **`FillStateReader.ReadIneligibilityAsync`**: a row is excluded when it is the platform's fixture
  (`SMOKE-`), its symbol is not a ticker (whitespace or longer than twelve characters), its identity never resolved (no exchange, no bar, an
  ingestion run exists), or its latest run records a **structural** refusal (*"carries no quotes element"*, *"does not list ticker"*, *"no
  timeseries data"*) — never a rate limit or an outage.
- **`FillScheduleDecision.Excluded`** and `FillSchedule.Excluded`: an excluded row carries the evidence that excluded it and a **zero-cost** plan,
  so the schedule neither prices nor attempts it.
- **The Opportunities page** shows *excluded* with the reason; a `Run` entry at zero cost reads *already current* rather than "0 call(s)".
- **Data hygiene**: `SEC PRESS RELEASES` — a news feed recorded as an opportunity — was **archived** through the audited route with a written
  reason. `SMOKE-ZZ` stays (the gates own it) and is excluded.
- Image `piq/webapi:3.3.76`.

## Probe

| Step | Result |
| :--- | :--- |
| Schedule before | 7 entries, `SMOKE-ZZ` and `SEC PRESS RELEASES` first by "need", both to be refused after spending calls |
| Schedule after the rules | `SMOKE-ZZ` **Excluded** (fixture), `SEC PRESS RELEASES` **Excluded** (*"not a ticker"*), the four real tickers current or deferred |
| After the archive | **6** entries; planned **0**; no provider call |
| Identity evidence | `SEC PRESS RELEASES`: exchange empty, 0 bars; `AMZN`: `NASDAQ`, 1 179 bars |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **829 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 132 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 126 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 97 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.76`, `sha256:650ec3fe…` |

## Residual

- **`ConnectorIngestionRuns.Detail` is null for the feed row**, so the structural-refusal rule did not fire on it; the symbol-shape and
  unresolved-identity rules did. The refusal rule remains for connectors that record the text.
- **`SMOKE-ZZ` remains in the store** by design (the gates depend on it) and is excluded from the schedule.
- **The ticker-shape rule is a narrow heuristic**; it is backed by the identity rule rather than replacing it.
- **Build marker `3.3.76`** — reload once and compare Settings → About.
- **Nothing else is open.**
