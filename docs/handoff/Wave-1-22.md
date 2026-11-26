# Wave Handoff Record · `WAVE-1.22` — Chart Completion, the recorded moving-average line

**Session**: `Stage-1-Wave-1.22` · **Date**: 2026-11-26 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.22` · wave range `WAVE-1.22` · item range `WI-0102`
**Successor**: `docs/handoff/Wave-1-19-Kickoff.md` (`WAVE-1.19`, Mermaid trees and event flow, entry item `WI-0039`)

## Scope

One item, one analytic. `WI-0102` is the line `WI-0037`'s title promised and `DEC-070` refused to compute in the browser:
the platform averages the recorded closes, records what it read, serves the series, and the chart draws it labelled with
the window. It is a **platform** item, not a chart item — the component draws a served series and computes nothing.

**Change tier: Standard.** No package, no migration, no schema change, no new route. The day-one decision that matters is
persisted-vs-recomputed, and recomputation on read is what keeps the tier here: a stored per-session table would have
been a migration and a **Significant** change needing a human `GO` (`AGENTS.md` §4, §5). None was sought, because none
was needed.

Five decisions were recorded **before the first edit** (`DEC-078` … `DEC-082`):

- **`DEC-078` — recomputed on read, with a per-point evidence fingerprint.** A pure `MovingAverageSeriesCalculator` over
  `RecordedBarSeries`; no table, no write path. Each point carries the window's first/last session, its session count and
  a SHA-256 digest of exactly those closes (`DEC-039`: the digest hashes evidence, never the clock).
- **`DEC-079` — the window is named and served.** `MA-50` by default, `?window=` clamped 2…200, label computed on the
  platform. The client prints the served label; it derives no window and no name.
- **`DEC-080` — an uncomputable point is absent.** The line starts at the first session with a full window behind it; a
  short history answers zero points and a note; a calendar gap in the recorded sessions widens the span a point reports
  instead of voiding it. No zero, no interpolation.
- **`DEC-081` — the line travels on the existing bars read.** An additive `movingAverage` section on
  `GET …/bars?take=&window=`; one read is one page of truth, and `sessionsRead` shows the `take + window - 1` history the
  read used.
- **`DEC-082` — the interop grows an argument, not an export.** `render(id, rows, line)` / `update(handle, rows, line)`;
  the four exports stay four, and the contract test was extended deliberately.

## What changed

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0102` | Record the moving-average series the price chart is not allowed to compute | `DONE` |

- **Domain (`PIQ.Domain/Analytics/MovingAverageSeries.cs`, new).** `MovingAverageWindows` (`Default 50`, `Minimum 2`,
  `Maximum 200`, `Name` → `MA-n`), `RecordedMovingAveragePoint` (value, window first/last session, window sessions,
  evidence digest), `RecordedMovingAverageSeries` (window, label, sessions read, computable points, points, note) and
  `MovingAverageSeriesCalculator.Compute` — a sliding sum over the recorded closes, rounded to four decimal places, with
  a point only where `window` recorded closes exist. Nine unit facts pin the arithmetic, both window edges, the leading
  gap, the short history, the calendar gap, the rounding and the digest.
- **Application (`OpportunityBarService`, `OpportunityBarSeriesModels`).** The service reads
  `take + window - 1` sessions (clamped to the repository's 2 000 ceiling), computes over the whole read, and serves
  points only for the drawn page, with the section's note distinguishing "nothing recorded", "not enough history" and
  "the line starts after the first drawn session".
- **Web API (`BarSeriesEndpoints`).** `?window=` added alongside `?take=`; the route, its name and `Opportunity.Read` are
  unchanged; the summary states the window bounds, the absence rule and that the evidence travels.
- **Client (`BarContracts`, `PiqChartPayloads`, `PiqPriceChart`, `piq-price-chart.js`).** The contract gains
  `RecordedMovingAverage`/`RecordedMovingAveragePoint`; `PiqMovingAverageLine.From` projects the served section (two
  facts); the component passes it as the interop's second payload and replaces the stale "No moving average is drawn"
  paragraph with a sentence built from what the read carried; the JS draws a `LineSeries` titled with the served label,
  maps the served values through unchanged, and removes the series when the read has no line.
- **Tests.** 14 new unit facts (9 domain, 2 payload, 2 interop contract, 1 client wire contract) and 2 new integration
  facts (the `take=3&window=4` read proves the extra history and the aligned points; a two-session history answers a
  stated absence).

## Validation

`docs/validation/validation-index.md` § `WAVE-1.22`. Numbers, not adjectives:

| Check | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit | **451 passed / 0 failed** (437 at open + 14 new facts) |
| Integration | **121 passed / 0 failed** (119 at open + 2 new facts) |
| Session seam | **7 checks passed, exit 0** |
| Publish (`wwwroot`, `.br`/`.gz` included) | **225 files / 37 402 706 B (35.67 MB)** — was 225 / 37 369 717 |
| Secret scan | **225 files**, 9 `.env` values, **0 hits** |
| Schema | **47 tables**, no migration added; `__EFMigrationsHistory` **8** rows (the standing "7" was one behind — see `WI-0108`) |

## Decisions recorded

`DEC-078` … `DEC-082` — all in `docs/handoff/decisions-log.md`, all taken at the session open, before the first edit.

## Discoveries logged, not absorbed

- **`WI-0108`** (`PROPOSED`) — the migration count in five validation sections and the standing baseline says **7** while
  `dotnet ef migrations list` and `__EFMigrationsHistory` both report **8**; the eighth,
  `20261121203637_WAVE14_ExpectationAssessmentMeasure`, was applied on 2026-11-21 and every later record copied the older
  number. This wave recorded the corrected figure and its measurement in its own section and in the forward baseline,
  and left the historical sections as written — they are evidence of what those waves measured.

No other discovery was absorbed and no scope was widened. `WI-0037`'s title is now truthful for its candles **and** its
line; the correlation (`WI-0103`) and the simulated distribution (`WI-0104`) remain `PROPOSED`, and the client still
computes neither.

## Next

`WAVE-1.19` — Mermaid: thesis trees and event flow (`WI-0039`). Seed: `docs/handoff/Wave-1-19-Kickoff.md`, regenerated with
this wave's numbers. Then `WAVE-1.20` (analyst workbenches), the order `DEC-073` records.
