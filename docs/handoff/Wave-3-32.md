# Wave Handoff Record · `WAVE-3.32` — Company News Per Ticker

**Session**: `Stage-3-Wave-3.32` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

The last major "no data" surface was news: the platform stored general market news and nothing tied to a ticker. The provider
contract (`NewsRequest.Symbols`) and the Finnhub company-news branch already existed — **nothing supplied a symbol**. `DEC-157`
makes the refresh ask for the ticker's news and record it against the opportunity.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0214` | A ticker's company news is read on the refresh and recorded against it | `DONE` |

## What changed

- **`src/PIQ.Application/Opportunities/OpportunityRefreshService.cs`** — after the record's other sources, resolves `INewsProvider` and
  asks `GetNewsAsync(new NewsRequest([symbol], now − 7 days, 20))`, ingesting through the same path with
  `JobId = "refresh:{principal}"`; `OpportunityRefreshResult` gains `NewsRows`; an unconfigured provider is a stated absence.
- **`src/PIQ.Client.Shared/OpportunityContracts.cs`** — `OpportunityRefresh.NewsRows`.
- **`src/PIQ.Client.Wasm/Pages/OpportunityDetail.razor`** — the refresh note names the news rows.
- **`src/PIQ.Application/Scheduling/TierRefreshScheduling.cs`** — the scheduled refresh counts news rows too.
- **Tests** — `OpportunityRefreshTests` binds `newsRows` and the note names it; `TierRefreshJobTests` carries the new result shape.
- **Image** `piq/webapi:3.3.39`.
- **Documentation** — `DEC-157`, the `WAVE-3.32` section and master row, this record, the validation section, `WI-0215` logged
  `PROPOSED` (the news job fanning out per tracked ticker), and the purge seed moved to `WAVE-3.33`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **792 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **176 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 106 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 82 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.39`, `sha256:83459cf9…`, **158 232 328 B** |

**Host probe, recorded:** a `pm` refresh of MSFT answered **`newsRows = 20`** — the store held **20 `NewsItems`** against the
opportunity, with real headlines — while Yahoo's snapshot refusal was still reported beside it. (The first attempt was refused by the
free tier's daily budget, 11/10, which is the policy from `DEC-154` working; the probe raised the tier to `Professional`, then restored
the free default.)

## Residual

- **Seven days and twenty items per refresh**: a freshness window, not an archive.
- **The news job still asks only the general feed** (`WI-0215`, `PROPOSED`): company news needs the refresh or a scheduled fan-out.
- **`Sentiment` stays `Unclassified`** — no scoring is claimed for a headline.
- **Purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-36-Kickoff.md`.
