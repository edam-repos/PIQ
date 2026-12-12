# Wave Handoff Record · `WAVE-4.1` — What a Valuation May Read

**Session**: `Session: Stage-4-Wave-4.1` · **Date**: 2026-12-12 · **Status**: `DONE`

## The direction

The lead: *"how can we get Multiples, DDM, and Asset-based fully supported, lets try to get those methods supported"*,
and on the plan's two Level-1 questions: *"all three sessions — approve the migration too"*. Recorded as `DEC-173`
(Stage 4 opens; a valuation is the arithmetic of the analyst's own inputs) and `DEC-174` (the seven nullable statement
facts and the SEC reader's missing forms and taxonomy, governing `WAVE-4.2`).

## Scope

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0239` | The valuation input read, and the coverage it reports | `DONE` |
| `WI-0240` | The peer cohort, and the multiples it can support | `DONE` |

## What changed

- **`ValuationAggregateCalculator`** (`src/PIQ.Domain/Analytics/ValuationInputs.cs`): trailing-twelve-month aggregates and
  the derived share count, with the basis that produced them — four consecutive quarters, the fiscal-year stub, the
  latest annual period, or a named absence. No clock, no I/O, no rounding before the boundary.
- **`ValuationCoverageCalculator`** (`ValuationCoverage.cs`): one verdict per PIQ 09 method, naming the fact the record
  lacks. Asset-based is absent by fact (no balance-sheet column) until `WAVE-4.2`; DDM is absent for a non-payer and
  present where dividends were recorded.
- **`PeerMultipleCalculator`** (`PeerMultiples.cs`): the median (odd and even), the counts, the exclusions and the range,
  with a **three-peer floor** — a two-company "median" is refused with its count.
- **`ValuationInputService`** + `GET /api/opportunities/{id}/valuation/inputs` and `…/valuation/cohort`, both under
  `Opportunity.Read`, the cohort optionally named with `?peers=` through the platform's one `CohortQuery`/`RiskCohort`
  rule. Neither route calls a provider and neither chooses a parameter.
- **The dividend is readable**: `RecordedBarModel.Dividend` and the client's `RecordedBar.Dividend`, populated from the
  stored `TradeBar.Dividend` column. The ingestion path had always written it; no read had ever served it, so DDM had no
  input even where the fact was recorded.

## The measurement that changed the design

The first probe against the live store refused `MSFT` and `NVDA` outright: **a 10-K reports a fiscal year, not a fourth
quarter**, so a filer's quarterly rows are Q1–Q3 of one year and Q1 of the next, and the "four consecutive quarters" rule
is correct but never satisfied. The delivered rule is the fiscal-year stub — `year + quarters so far − the same quarters a
year earlier` — with a fallback to the latest annual period and a refusal when the prior-year quarter is missing.
Recorded in the architecture record §3.1.1 so no later session re-derives it.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **847 passed / 0 failed** (829 at open, +18) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **198 passed / 0 failed** (193 at open, +5) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks, exit 0** |
| Live probe (hosted store, `pm`, port 5199) | `AAPL` basis *latest annual period*, DPS **0.80**, close **338.65**, DCF/PeerMultiples/DDM **true**; `MSFT` stub basis, revenue **346 445 M**, EPS **19.15**, shares **7.45 B**; `AMZN?peers=AAPL,MSFT,NVDA` → **P/E median 22.97**, **P/S median 9.46**, n = 3 |

## Residual (reported, not changed)

- **No Technology ticker reaches three assessable peers on this record** — `AAPL`, `MSFT`, `NVDA` are measurable, `TSM`
  is not, so a sector cohort yields n = 2 and no median. The explicit `?peers=` cohort is what makes the method usable
  until the universe widens (`WI-0136`); the floor itself stays at three.
- **`TSM`'s zero statements are a reader gap**: it files a `20-F` tagged in `ifrs-full`. `DEC-174` / `WAVE-4.2` widens
  both; until then the absence is named.
- **A stale integration expectation was corrected, not the reader**: `EventMetadataIngestionTests` still expected the
  pre-`WAVE-3.49` filing title. The assertion was corrected and the correction is recorded in the validation index.
- **The container image was not rebuilt** (no client or schema change): `piq/webapi:3.3.76` still serves the previous
  build, and the probe ran on a locally started host at 5199 pointed at the hosted store.
- **`UNKNOWN` is in the hosted store** — a row with no symbol, presumably from an interrupted ingestion. It is not a
  peer (no sector) and blocks nothing; it is reported here rather than deleted.

## Next

`WAVE-4.2` — *The Balance Sheet the Methods Need* (`WI-0241`, `WI-0242`), opened by `DEC-174` which is already accepted:
the seven nullable statement columns with explicit precision, the SEC concept map from ten slugs to twenty-one, the
`20-F`/`40-F`/`6-K` forms and the `ifrs-full` fallback, then enterprise value, EBITDA and the per-share conversion with
their provenance. It is the `Significant` change the lead approved, and it is the only thing between the record and
EV/EBITDA plus the asset floor.
