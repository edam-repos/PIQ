# Wave Kickoff · `WAVE-5.2` — Real Data

**Session**: `Session: Stage-5-Wave-5.2` · **Tier**: **`Standard` per item** — no schema, no package, no new capability ·
**Status**: `PROPOSED`, ready to open · *Opened by* `DEC-189` (the data wave first, the Yahoo chart as the bulk source)

## Why this wave, and what it inherits

`WAVE-5.0` registered the pool and the lead chose the data track over deployability for now (`DEC-189`). Until the record carries
real, complete market data, the platform's flagship analytical answers are *named absence*: the valuation methods read a
trailing-twelve-month record that the ingestion path filled from a handful of SEC facts, and the market snapshot that would carry
a current price is the one endpoint the free provider answers `401`.

What it inherits: the Yahoo chart connector with a date range (`GetDailyBarsAsync(symbol, from, to)`), the canonical ingestion
path that already wrote 1 237 bars for a tracked ticker, the fill plan and its refresh budget (`DEC-169`), and the record's
honest absences (`DEC-042`).

## Scope

| WI | Priority | Title | What "done" means |
| :--- | :--- | :--- | :--- |
| `WI-0297` | `P1` | Bulk historical EOD ingestion and its data-source decision | The source is recorded (`DEC-189`: the Yahoo chart), and a bulk read fills the tracked tickers year by year through the existing connector and ingestion path, reporting the requests it will spend before it spends them and the sessions it wrote after |
| `WI-0298` | `P2` | Carry the current price and quote instant into `MarketStatistics` | The snapshot carries a price **and its instant**, or the column is a named absence; the quote endpoint's `401` is named, not papered over |
| `WI-0299` | `P2` | Make ingestion consistent across the two stores | One write path produces the same fact in the system of record and the search store, and a mismatch is detectable |
| `WI-0300` | `P2` | Give provider payloads their own artifact category | The catalog names a provider payload as a payload, not as research |
| `WI-0301` | `P2` | Ingest option chains and dividends | Chains and dividends arrive through the connector contract, not appended rows |
| `WI-0302` | `P2` | An ingestion path for `OptionContracts` | The exposure reads compute over a recorded chain rather than a fixture |
| `WI-0303` | `P3` | Record the correlation a matrix needs | The matrix is reproducible from a recorded input, not recomputed from a live read |
| `WI-0304` | `P3` | Decide the dispersion floor when the anchor is zero | The decision is recorded and the read says which side of it a series falls on |

## What exists (do not rebuild)

| Piece | Where | State |
| :--- | :--- | :--- |
| The connector | `src/PIQ.Infrastructure/Connectors/YahooConnector.cs` — `GetDailyBarsAsync(symbol, from, to)`, chart-v8 | works; `GetMarketStatisticsAsync` (quote-v7) answers `401`/`429` on this host |
| The ingestion path | `ICanonicalIngestionService.IngestAsync` → canonical writer → bars, provenance rows | writes bars, records the ingestion run and its retrieved instant |
| The budget | `RefreshPolicy` / the fill plan (`DEC-169`, `WI-0212`) | reports a plan's cost before it is spent |
| The bar backfill | `IOpportunityBarService` / the client's *Backfill history* (one ticker, year by year) | the shape a bulk read extends to every tracked ticker |
| The honest absence | `DEC-042`, the coverage read | every absent fact is named, never a zero |

## Binding constraints

* **One source, recorded.** The bulk read uses the Yahoo chart through the connector; a second provider is a decision, not an
  implementation detail (`DEC-189` point 2).
* **The budget is stated before it is spent.** A bulk run reports its request count (one per ticker-year) and refuses to exceed
  the tier; a partial run says what it skipped.
* **No fabricated price.** `MarketStatistics` carries a price only with its instant; the quote endpoint's `401` is a named gap.
* **The two stores agree or the difference is visible.** A fact written to one and not the other is detectable, not silent.
* **No package, no schema change, no new capability** (a schema change would be migration **17** and its own decision).

## Configuration & secrets

The provider keys and quotas are configuration, not values in the repository: a bulk run needs the Yahoo path to be reachable
(it is, for the chart) and needs no key today; any keyed provider would need the `.env` pattern (`DEC-016`) and the lead's
authorization for the tier.

## Decisions to take on day one

1. **The bulk read's trigger**: a service call on demand, or the existing backfill extended to every tracked ticker — and whether
   it runs in the hosted group at all.
2. **The window**: ten years per ticker (about 2 500 sessions) or the whole chart history; the request count follows directly.
3. **`WI-0298`'s source**: keep the quote endpoint as the declared gap, or record the price from the chart's last bar **with its
   session** (which is what the valuation already reads) and let the snapshot carry that instead.
4. **The two-store rule**: write-then-project with a reconciliation read, or one transactional write with the projection as a
   derived artifact.

## Verified commands (run in `WAVE-5.0`, 2026-12-14)

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false   # 0/0
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit              # 1090 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration       # 248 passed / 0 failed
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin    # 24 routes / 179 assertions
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst  # 22 routes / 128 assertions
pwsh -File tools/Invoke-HostedSmokeTest.ps1                # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                    # 7 checks
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.4.4 # then bump compose.hosted.yaml's pin and force-recreate api
```

**No migration is expected.** The schema is **16** migrations / **55** tables on both stores.

## Known traps

* **The quote endpoint answers `401`** on this host (`WI-0208`): do not spend a wave proving it; name the gap.
* **The refresh budget is real.** A bulk read that ignores it will meet the tier's ceiling mid-run and leave a partial record;
  report the plan first, as the fill plan does.
* **The shared store's "today"** (`WI-0289`): a test that reads the real day depends on every other run that day — fix a probe
  instant.
* **The pinned image tag**, the `data-*` boolean, `[InlineData(null)]`, and the one control style: the usual traps, all recorded
  in the previous kickoffs.
* **A bulk read is not a test.** The integration facts must not call a provider; they seed the record and assert the read.

## Definition of Done

The eight items `DONE` with evidence in `backlog-index.md`; the source decision recorded (`DEC-189`); a bulk read that reports
its plan and writes through the ingestion path (proved against a seeded payload, never a live provider in a test); the quote
gap named; the two-store rule and the completeness items each with their unit/integration facts; Release **0/0**; both suites
green; render/smoke/seam recorded; `current-handoff.md`, a history row and a closure record; and `WAVE-5.1` still `PROPOSED`
with its trigger.

## First three moves

1. Read `DEC-189`, the register, and `YahooConnector.GetDailyBarsAsync`; decide the trigger and the window.
2. Build the bulk read as a **plan-then-run**: the plan says how many requests and which ticker-years, the run writes through the
   ingestion path; an integration fact proves it against a seeded provider payload.
3. Then the completeness items in the register's order, each with its fact, and the quote gap named rather than filled.
