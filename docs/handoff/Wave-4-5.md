# Wave Record · `WAVE-4.5` — The Spectrum and the Recorded Assessment

**Session**: `Stage-4-Wave-4.5` (2026-12-14, `WI-0248`, `WI-0249`, and the gate repair `WI-0289`) · **Status**: `DONE` ·
**Tier**: **`Significant`** (a new recorded table and **migration 14**) · **Decision**: `DEC-184`

## The wave

`WAVE-4.4` left four calculators that each answer a question and cannot answer it together. This wave is the combination: the
bear/base/bull spectrum over the analyst's authored weights, the probability-weighted value a reader takes away, the two
measures of how far the numbers are from each other — and the immutable row that makes the answer reproducible from the inputs
it used rather than remembered.

PIQ 09 §9.1 records that the document's own exemplar does not reconcile (its composite row is consistent with itself and not
with the method rows above it), so this wave's acceptance test is **reproducibility**: the same inputs must produce the same
numbers, and every number must name the arithmetic that made it.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `ValuationSpectrumCalculator` (`src/PIQ.Domain/Analytics/ValuationSpectrum.cs`) | Composes the four methods per scenario into `ValuationSpectrumModel`: the composite `Σ wₘ vₘ / Σ wₘ` over the methods that produced a value **and** carry a weight, with the **method count** and the **weighted share**; the weighted value `Σ pₛ cₛ / Σ pₛ` with the scenario count and probability mass; the weighted standard deviation about it; the range; and the base-case disagreement as an amount and a percentage. Pure: no clock, no I/O, no write |
| The floor | Carried in the same table with **weight zero**, labelled *Liquidation floor*, and outside the composite and the weighted value (`DEC-184` point 3) |
| The refusals | A weight set or a probability set that does not sum to one within `0.0001` is refused **before any arithmetic**, with the sum it measured (`DEC-184` point 7) |
| The evidence fingerprint | SHA-256 over the set fingerprint and version, the aggregates that entered, and the cohort's medians with their counts. The last close is **outside** it: it enters no method's arithmetic (`DEC-184` point 8) |
| `ValuationAssessment` (`src/PIQ.Domain/Models/`, table `ValuationAssessments`) | One immutable row: the set id **and** version, the three composites, the weighted value, the scenario count and mass, dispersion, range, disagreement and its count, the floor, the per-method detail as `SpectrumJson`, the evidence fingerprint, the rationale, the author and the instant |
| `ValuationAssessmentService` | `POST …/valuation/assessment` computes and records one row (201); it verifies the set it read is still the current version and answers **409** asking for a re-run if not; **409** with the reason when no set is recorded; **400** on a blank rationale. `GET …/valuation` serves the latest row or the named absence. It writes **no** score, expectation, thesis state or recommendation |
| Routes | `POST /api/opportunities/{id}/valuation/assessment` (`Analytics.Execute`) and `GET …/valuation` (`Opportunity.Read`). No new capability (`D6`) |

## The live numbers

On the integration record (four seeded quarters: revenue 800, net income 400, free cash flow 200, dividends 2.00, ten derived
shares; a balance sheet of 5 000 assets and 3 000 liabilities) with an authored set naming three P/E peers (18 / 22.5 / 31.25),
weights 0.4/0.4/0.2, a three-year horizon, 2.5% terminal growth and 2% dividend growth:

| Piece | Value |
| :--- | :--- |
| Peer multiples (P/E at the cohort's 22.5 median) | **900** per share |
| Discounted cash flow (the `WAVE-4.4` figure on this record) | **316.5382** |
| Dividend discount (2.00 × 1.02 ÷ 0.08) | **25.50** |
| Base composite | **0.4 × 900 + 0.4 × 316.5382 + 0.2 × 25.50 = 491.7153**, count 3, weighted share 1.0 |
| Liquidation floor | **200**, weight **0** |
| Weighted value | the four-decimal weighted mean of the three composites, with the mass it used |

## Decisions taken

`DEC-184` settles the four day-one questions and six more besides: the composite's weighting and the count/share that travel
with it; the multiples' **single** entry per scenario (P/E → P/S → EV/EBITDA, never averaged with each other); the floor's
exclusion, visible in the answer rather than only in prose; the weighted value's renormalisation when a scenario is absent; the
dispersion as a *weighted* standard deviation with the range beside it; the disagreement over the base case with its count; the
refusal of a malformed contract; the fingerprint's scope; re-record rather than recompute; and that the assessment moves nothing.

## Finding recorded, not tuned

The document's exemplar could not be an acceptance test, and the wave did not pretend otherwise: every unit fact is a
hand-computed example (125 over four methods, 150 over two at a share of 0.8, 100 from 80/100/120, 48.9898 where an unweighted
deviation would be 50, 20/100 = 20% disagreement), and the live figures are the four calculators' own, combined.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **1011 passed / 0 failed** (990 before; 21 new facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **234 passed / 0 failed** (229 before; 5 new facts, plus the `WI-0289` gate repair) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **21 routes / 147 assertions**, exit 0 (no page changed) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0, on image `piq/webapi:3.3.93` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **14** — `20261214111835_WAVE45_ValuationAssessments`; development **54** tables / **14** migrations, hosted **54** / **14** (neither carries a Hangfire table) |
| Image | **`piq/webapi:3.3.93`**, id `sha256:26ec72b2…`, **158 813 753 B**; `compose.hosted.yaml` re-pinned and the container recreated |

## Residual

* **No client, no read method in the browser.** The assessment is reachable by API only; `WAVE-4.7` (the panels) and `WAVE-4.11`
  (the board) are where it is read, and the client's `PiqApiClient` gained nothing this wave because nothing calls it yet.
* **The multiples' single entry is a choice, not a measurement.** P/E is preferred, then P/S, then EV/EBITDA; the others stay
  visible in the cohort read and in the recorded detail.
* **The dispersion assumes the probabilities are the author's**, and they are: it measures the spread of the authored scenarios,
  not a likelihood the platform chose.
* **A set recorded before a rule changed** is refused at assessment time (409) rather than repaired. Nothing rewrites a recorded
  set (`DEC-179`).
* **`WI-0289` was found by this wave's gate.** `RefreshBudgetBasisTests` read the real day and asserted its own label appeared in
  a refusal that names only the three largest labels of that day; on a day whose shared store held three busier labels it failed
  for a reason the code never had. Both facts now read a fixed probe day. No `src/` change.

## Next

`Session: Stage-4-Wave-4.6` — `WAVE-4.6`, `WI-0250` (the margin of safety and the maximum price) and `WI-0251` (the staged plan).
Seed: [Wave-4-6-Kickoff.md](Wave-4-6-Kickoff.md). It inherits a recorded weighted value to multiply and a recorded instant to
attribute it to.

