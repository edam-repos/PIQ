# Wave Kickoff · `WAVE-4.5` — The Spectrum and the Recorded Assessment

**Session**: `Session: Stage-4-Wave-4.5` · **Tier**: **`Significant`** (a new recorded table and **migration 14**, against **13**
applied today) · **Status**: `PROPOSED`, ready to open

## Why this wave, and what it inherits

`WAVE-4.4` is closed: the four methods are pure calculators over one input record (`DEC-181`) and a cohort argument
(`DEC-183`), each producing a value or a named absence per scenario. What does not exist is the **spectrum**: bear/base/bull
per method, the probability-weighted composite, the dispersion and the disagreement — and the **recorded row** that makes a
number reproducible from the inputs it used.

The sample workbook's first sheet already shows the target shape: one row per company, a value per method, a composite per
scenario, a weighted value, a margin, a maximum entry price and a required change.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0248` | The spectrum and the probability-weighted composite | Per scenario: the method values, the scenario composite over the **authored method weights** (only the methods that produced a value in that scenario, with the count carried), the weighted value over the authored probabilities, the dispersion, the range and the base-case disagreement. A scenario with no assessable method is `null` with its reason — never zero |
| `WI-0249` | The recorded assessment row and its read | One immutable `ValuationAssessment` row: the assumption-set id **and** version, the per-method values and absence reasons, the composite per scenario, the weighted value, dispersion, agreement, the evidence fingerprint and the rationale — plus the read that serves the latest one, or the named absence saying why there is none |

## What exists (do not rebuild)

* `ValuationMethodInputs` and `ValuationMethodInputService` — the one input record and its assembler (`DEC-181`).
* `DiscountedCashFlowCalculator` (with its nine-cell grid), `PeerMultiplesCalculator` (+ `PeerMultipleSet`), and
  `DividendDiscountCalculator` + `AssetFloorCalculator` — all pure, all absence-carrying, all rounded once at four decimals.
* `PeerMultipleSetBuilder` — the cohort's medians as an argument.
* The assumption set (`DEC-179`) with its version and fingerprint, and the authored method weights that sum to 1.
* The precedent for a recorded assessment: `ExpectationScenarioAssessment` / `OpportunityMetricAssessment` — `IsAssessable`,
  nullable scenario values, a fingerprint, a rationale, immutable once written.

## Binding constraints

* **The composite uses the authored weights** (`D7`, revised): peer / DCF / DDM, summing to 1, never an equal weighting and
  never a weight the platform invents. Over a scenario, the composite is `Σ wₘ × vₘ / Σ wₘ` **over the methods that produced a
  value in that scenario**, and the count of methods used travels with it.
* **The asset floor is not weighted and does not enter the composite.** It is reported beside the spectrum (PIQ 09 §3.4, and
  the set's three weights). Averaging a liquidation floor with going-concern values would be a fourth opinion pretending to be a
  fourth measurement.
* **The version is part of the answer.** The row records the set id **and** version, and the read names them; an assessment
  whose inputs cannot be named is not reproducible and is not recorded.
* **A scenario with nothing assessable is `null` with its reason**, not zero, and a composite over zero methods is an absence.
* **The assessment moves no score, creates no expectation, recommends nothing.** It records arithmetic over authored inputs
  (`DEC-111`, `DEC-173`).
* **Migration 14** — the count is **13** on both stores today; record both conventions after applying it.

## Decisions to take on day one

1. **The dispersion's definition.** Recommendation: the **weighted standard deviation** of the scenario composites about the
   weighted value, with `n` and the weights named, and the **range** (min/max) beside it — a spread with no definition is not a
   number.
2. **The agreement measure.** Recommendation: `max(vₘ,base) − min(vₘ,base)` over the base-case methods, as a percentage of the
   base composite, with the count — the document's own "disagreement between methods" made checkable.
3. **What the fingerprint covers.** Recommendation: the assumption-set fingerprint, the recorded aggregates that entered the
   arithmetic and the cohort's medians, in one digest — so re-running on unchanged evidence reproduces it and any change is
   visible.
4. **Whether an assessment is recomputed or re-recorded** when the set changes: recommendation: **re-recorded** as a new row
   naming the new version; the old row stays readable (the `DEC-179` posture).

## Verified commands

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
dotnet ef migrations add WAVE45_ValuationAssessments --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.93
# then bump compose.hosted.yaml's pinned tag to 3.3.93, or the container keeps running the previous image:
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Invoke-HostedSmokeTest.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin
pwsh -File tools/Verify-SessionSeam.ps1
```

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag** — building a new one and recreating without editing the pin runs the previous
  image. Check `docker inspect piq-hosted-api --format "{{.Config.Image}}"`.
* **`dotnet ef` with `--no-build` uses the Debug output** — build Debug first after a model change, and record **both**
  migration counts (`__EFMigrationsHistory` and `sys.tables`).
* **A `decimal?` gets no precision from the convention** — declare `HasPrecision` on every new decimal, nullable or not.
* **The composite must refuse a weight set that does not sum to 1** — the set validator already does at authoring time, but the
  calculator must not assume it (a set recorded before a rule changed still exists).
* **`[InlineData(null)]` crashes the in-process runner** — write a separate `[Fact]`.
* **A plain `@bind` listens to `change`, not `input`** (a render-script trap if a page is touched).
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor.
* **The render gate owns exactly one fixture** — the group `Render fixture`; leave it empty.

## Definition of Done

`WI-0248` and `WI-0249` `DONE` with evidence in `backlog-index.md`; unit facts for the composite over four, two and one method
(the count travels), the weighted value against a hand-computed example, a scenario with no method, dispersion and range over
known values, and the disagreement; integration facts that record an assessment on the real store and read it back; migration
**14** applied on both stores with both counts; Release **0/0**; both suites green; smoke and render recorded;
`current-handoff.md`, a history row and `Verify-SessionSeam.ps1` exit 0; and **`WAVE-4.6`** (the buy arithmetic) unblocked with a
recorded assessment to multiply.

## First three moves

1. Read `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.6–3.7 (the spectrum, the weighted value, the margin) and
   `docs/handoff/Wave-4-4.md` (what the four calculators return, and their absences).
2. Write the day-one decision (`DEC-184`) for the composite's weighting rule, the dispersion and agreement definitions, and the
   fingerprint — **before** the calculator.
3. Build `WI-0248` only: the composite calculator and its hand-computed facts, then stop, commit and record the numbers before
   the table.
