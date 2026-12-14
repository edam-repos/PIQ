# Wave Record · `WAVE-4.6` — The Buy Arithmetic and the Staged Plan

**Session**: `Stage-4-Wave-4.6` (2026-12-14, `WI-0250` and `WI-0251`) · **Status**: `DONE` · **Tier**: **`Significant`** (a new
recorded table and **migration 15**) · **Decision**: `DEC-185`

## The wave

`WAVE-4.5` closed with one immutable row holding the spectrum: the three scenario composites, the probability-weighted value,
the dispersion, the range and the disagreement, each naming the assumption-set version and the evidence fingerprint it came
from. This wave is what turns that number into a decision **the analyst owns**: the margin of safety, the maximum price, the
distance from the last recorded close, and the staged plan — a tranche ladder or an instalment schedule — as a record of
intention. PIQ 09 §5.4 and §5.5, and §2's methods as arithmetic over authored numbers.

The updated document moved Step 5: §5.5 is now *pattern-based entry timing* (`WAVE-4.9`/`WAVE-4.10`); the execution tactics
survive as §2's methods only. This wave delivers the **plan**, not the execution: no order, no broker, no fill, no position
(`D9`). The platform recommends nothing (`DEC-111`, `DEC-173`), and every answer says so.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `ValuationMaximumPriceCalculator` (`src/PIQ.Domain/Analytics/ValuationMaximumPrice.cs`) | PIQ 09 §5.4 as arithmetic: `maximum price = composite × (1 − margin)` at the recorded weighted value **and** at each recorded scenario composite, carrying the composite it multiplied. The distance is `(maximum price − last close) / last close`, served as an amount, a percentage and a **direction word** (`above` / `below` / `level`), with one sentence that labels it a distance and says it is not a signal — an **absence**, never zero, when no bar is recorded. The document's 10–15% / 25–35% bands travel as **text** and are never applied. Pure: no clock, no I/O, no write |
| The margin's band | `(0, 1)`, refused twice: by `ValuationAssumptionRules` at authoring (**400** naming `marginOfSafety`, narrowing `DEC-179`'s `[0, 1)` per `DEC-185` point 7) and by the calculator for a set recorded before the rule, served as a named refusal rather than repaired |
| `GET …/valuation` | now serves the recorded assessment **and** the maximum price derived from it: the margin of the set the row **names** (never the current set's, so a re-authored margin cannot re-price a recorded value), the record's last close, and the disclosure sentence on every answer |
| `ValuationExecutionPlan` (`src/PIQ.Domain/Models/`, table `ValuationExecutionPlans`) | One immutable row: `Shape` ∈ {`Tranches`, `Instalments`}, the ladder as `TranchesJson` (allocation percent, absolute price, authored discount), the instalment terms as columns (`InstalmentAmount`, `InstalmentCadence`, `InstalmentCount`), the **stored** `NotAnOrderStatement`, the rationale, the author, the instant — and the inputs it names: the assessment id, the set id **and** version, the weighted value, the margin, the last close **and its session**. An **intention** rather than a measurement, and the entity says so |
| `ValuationPlanRules` (`src/PIQ.Domain/Analytics/ValuationPlanRules.cs`) | The pure validator: shape named, the two shapes never mixed, allocations summing to 100% within **0.0001** (a 33/33/24 ladder is refused naming **90**), prices positive and **strictly descending**, a cadence from {`Monthly`, `Quarterly`, `SemiAnnual`, `Annual`}, a count positive, and each rung's price equal to the recorded weighted value less its stated discount within **0.0001** — the discount and the absolute are one fact, not two claims |
| `ValuationExecutionPlanService` + routes | `POST /api/opportunities/{id}/valuation/plan` (`Thesis.Modify`) records one row naming the **latest** assessment (**409** naming both ids when it is not; **409** when none is recorded or the latest holds no weighted value; **400** with every rule refusal); `GET …/valuation/plan` (`Opportunity.Read`) serves the latest or the named absence. A second plan is a second row. No update route, no delete route, no execution route |

## The live numbers

On the integration record (four seeded quarters: revenue 800, net income 400, free cash flow 200, dividends 2.00, ten derived
shares; a balance sheet of 5 000 assets and 3 000 liabilities) with an authored set at a **20%** margin, an assessment at a
recorded weighted value, and one recorded session at **400**:

| Piece | Value |
| :--- | :--- |
| The unit example's headline | **491.7153 × 0.8 = 393.3722** |
| Its scenarios | 400 / 491.7153 / 600 at 20% → **320.0000 / 393.3722 / 480.0000** |
| The distance at a 400 close | **−6.6278**, i.e. **1.6570% below** — direction word `below` |
| The distance at a 350 close | **+43.3722**, i.e. **12.3921% above** — direction word `above` |
| The workbook's ladder on a 500 weighted value | 20/25/30% → **400 / 375 / 350**, allocations 33/33/34 = **100** |
| The plan's recorded inputs on the store | assessment id, set version **1**, margin **0.20**, close **400**, prices `round(weighted × (1 − discount), 4)` |

## Decisions taken

`DEC-185` settles the five day-one questions and four more besides: the maximum price is served per scenario and as one
headline (the weighted value's); the distance stops being arithmetic at the adjective, never at the subtraction; the two bands
are text and never a default; one plan table carries both shapes behind a discriminator; the ladder is authored as discounts
**and** absolutes and the record proves they agree; the plan names the assessment, the set and version, the weighted value, the
margin and the close it used; the margin's band is `(0, 1)` and the conflict with `DEC-179`'s `[0, 1)` is recorded rather than
resolved silently; the not-an-order statement is a **field**; and the platform recommends nothing.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **1051 passed / 0 failed** (1011 before; 40 new facts — 18 for the arithmetic, 22 for the plan) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **240 passed / 0 failed** (234 before; 6 new facts — the maximum-price read and the five plan facts) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **21 routes / 147 assertions**, exit 0 (no page changed) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0, on image `piq/webapi:3.3.94` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **15** — `20261214115921_WAVE46_ValuationExecutionPlans`; development **55** tables / **15** migrations, hosted **55** / **15** (neither carries a Hangfire table) |
| Image | **`piq/webapi:3.3.94`**, id `sha256:3c9c9278…`, **158 889 433 B**; `compose.hosted.yaml` re-pinned and the container recreated |

## Finding recorded, not tuned

The document's own numbers are not the acceptance test — its exemplar does not reconcile (`PIQ 09 §9.1`), and its 20–30%
sensitivity claim is a claim about one input set (`WAVE-4.4`). Every unit fact here is a hand-computed example, and the live
plan's prices are computed by the test from the recorded weighted value rather than copied from the document. The margin's band
is the one place the wave changed an existing rule, and it changed it toward the binding constraint with the conflict written
down (`DEC-185` point 7).

## Residual

* **No client, no panel.** Both the maximum price and the plan are reachable by API only; the workbench and detail panels are
  `WAVE-4.7` (`WI-0252`, `WI-0253`) and the board is `WAVE-4.11`. `PiqApiClient` gained nothing.
* **The maximum price is derived, not recorded.** The composites are recorded; the multiplication is re-derived on every read
  from the row, the margin of the set it names and the current close. The distance therefore moves with the session, and the
  plan records the close **it** used so a plan is not re-priced.
* **The ladder does not sort itself.** An ascending ladder is refused, not re-ordered: the record states what the analyst meant.
* **A plan is not a quantity.** Allocation percent at a price level, or an amount per instalment — never a share count or a
  position (`D9`).
* **The margin's band changed under `DEC-179`.** A set recorded with a margin of exactly zero is now refused at authoring (400)
  and served a named refusal on the maximum-price read; nothing rewrites it.

## Next

`Session: Stage-4-Wave-4.7` — `WAVE-4.7`, `WI-0252` (the valuation panels) and `WI-0253` (the surface's evidence). Seed:
[Wave-4-7-Kickoff.md](Wave-4-7-Kickoff.md). It inherits a recorded maximum price and plan to draw, and computes nothing in the
browser.
