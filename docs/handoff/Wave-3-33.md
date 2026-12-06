# Wave Handoff Record · `WAVE-3.33` — The News Job Fans Out Per Ticker

**Session**: `Stage-3-Wave-3.33` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`DEC-157` recorded a ticker's company news on the refresh; the scheduled news job still asked only for the market-wide feed. This wave
executes the follow-on `DEC-157` named: a symbol-scoped provider is asked once per **tracked** ticker, and the rows are recorded against
the opportunity. No new decision was needed.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0215` | The news job fans out per tracked ticker | `DONE` |

## What changed

- **`src/PIQ.Domain/Interfaces/ConnectorProviderInterfaces.cs`** — `ICompanyNewsProvider`, a marker over `INewsProvider` that says a
  provider can be asked about one symbol.
- **`FinnhubConnectors.cs`** — `FinnhubNewsConnector` implements it (its request branch already built `/company-news?symbol=…`).
- **`src/PIQ.Application/Scheduling/NewsIngestionJob.cs`** — keeps the market-wide pass, then asks each company-news provider once per
  tracked ticker (`ITrackedTickerReader`), ingesting against the ticker's opportunity id, stopping when `IRefreshPolicy` refuses; the
  `IngestAsync` helper gained the optional opportunity id.
- **Tests** — `NewsFanOutTests` (2: the fan-out with attribution and totals; a spent budget stops it).
- **Image** `piq/webapi:3.3.40`.
- **Documentation** — the `WAVE-3.33` section and master row, this record, the validation section, and the purge seed moved to
  `WAVE-3.34`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **794 passed / 0 failed** (792 + 2) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **176 passed / 0 failed** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.40`, `sha256:61ad23da…`, **158 235 834 B** |

## Residual

- **The fan-out is proved by unit facts**, not by waiting for the hourly cron: the scheduler is the scheduler's business and the hosted
  group keeps it off.
- **One call per ticker per run** — a large watch list spends the budget in order and stops honestly.
- **`Sentiment` stays `Unclassified`**: a headline is recorded, not scored.
- **Purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-34-Kickoff.md`.
