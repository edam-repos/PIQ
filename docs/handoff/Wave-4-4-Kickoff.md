# Wave Kickoff · `WAVE-4.4` — The Four Methods

**Session**: `Session: Stage-4-Wave-4.4` · **Tier**: `Standard` (pure arithmetic in `src/PIQ.Domain/Analytics/`; **no table,
no migration, no route, no package**) · **Status**: `PROPOSED`, ready to open

## Why this wave, and why now

`WAVE-4.3` closed the gap that held the whole chain: the analyst's own parameters are now a recorded, versioned set
(migration **13**, `DEC-179`), and `GET /api/opportunities/{id}/valuation/assumptions` serves them with the version and the
content fingerprint. Everything the four methods read therefore exists:

| What a method reads | Where it lives now |
| :--- | :--- |
| TTM revenue, net income, EPS, FCF, operating income, D&A, dividends, share count, last close, the balance sheet | `ValuationAggregates` (`ValuationAggregateCalculator`, `WAVE-4.1`/`4.2`) |
| Growth, discount rate, peer multiple, dividend growth, probability, per scenario | `ValuationAssumptionSetModel.Scenarios` (`WAVE-4.3`) |
| Horizon, terminal growth, margin of safety, preferred equity, intangibles, the three method weights | `ValuationAssumptionSetModel` (`WAVE-4.3`) |
| Peer medians | `ValuationCohortModel.AuthoredMedians` (per metric) or `Pe`/`Ps` (tracked cohort) |

Until this wave lands, the platform can state every input and compute nothing — which is the honest state, but not the
useful one.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0245` | DCF, and the sensitivity the document only claims | Per scenario: `FCF₀ × (1+g)^t` over the set's horizon, discounted at the scenario's rate, plus a Gordon terminal value, divided by shares. Plus the **nine-cell grid** (±100bp on `r`, ±50bp on `g_term`) with each cell's measured percentage change against the base cell. `r ≤ g_term` is an **absence with its reason**, per scenario and per cell — never a large number. |
| `WI-0246` | The multiples over the recorded cohort | P/E from TTM net income × the peer median, P/S from TTM revenue × the peer median, EV/EBITDA where `WAVE-4.2` made it derivable — each per share, each labelled **TTM**, each absent naming its missing component or its unavailable median. Uses the **authored** cohort when the set names peers and says which it used. |
| `WI-0247` | The dividend discount and the asset-based floor | Gordon value from the recorded dividend events (`r ≤ g_div` → absence; a non-payer → absence naming that no dividend was recorded, **never** a zero). The asset floor `(assets − liabilities − authored preferred − authored intangibles) / shares`, labelled a **liquidation floor**, absent per missing term naming the term. |

**This wave may split** into `WAVE-4.4-Refinement` for `WI-0247` if the budget is spent — **declared at the start**, not
discovered at the close (`AGENTS.md` §7). `WI-0247` is the item to move: the floor has no bearing on the composite's shape.

## What already exists (do not rebuild)

* `ValuationAggregateCalculator`, `ValuationDerivations`, `ValuationCoverage`, `ValuationInputService` — the derived facts
  and the per-method coverage verdicts. The calculators take these **values**; they never call the service.
* `ValuationAssumptionRules` / `ValuationAssumptionService` — the authored numbers and the validator. `GetActiveAsync`
  returns the current set; the calculators take a **narrow parameters record** built from it, so `PIQ.Domain` does not
  depend on `PIQ.Application`.
* `PeerMultipleCalculator.Median` and `PeerMultipleMedian` — the median with its count, excluded count and range, refusing
  below **3** assessable peers. Reuse it; do not write a second median.
* `RecordedBarSeries` now exposes `Dividend` (`WI-0242`), which is what DDM reads.
* The `ValuationCohortModel` already carries `AuthoredPeers` and `AuthoredMedians` (one median **per metric**).

## Binding constraints

* **No recommendation, no target, no rating, no order.** No field is named `target`, `buy`, `sell`, `rating` or
  `recommendation`. A maximum price is a multiplication and belongs to `WAVE-4.6`.
* **Pure arithmetic in `PIQ.Domain/Analytics/`.** No database, no `IConfiguration`, no clock, no provider. A calculator is a
  function of its inputs and returns a value **or** a named absence with its reason.
* **No route per method.** The assessment route is `WAVE-4.5`'s; this wave ships calculators and their unit facts.
* **Round once, at the boundary.** Compute in `decimal`, round the served value once.
* **The version travels.** Every result must be attributable to the set it used: the calculator takes the set's version and
  fingerprint as inputs and the composition records them (`WAVE-4.5`), so a value cannot be quoted without its inputs.
* **Absence is a result.** `r ≤ g_term`, `r ≤ g_div`, no recorded dividend, no shares, no TTM figure, a median below three
  peers, a missing balance-sheet term — each is an absence naming the fact, never a zero and never a guess.
* **The document's figures are claims to measure, not constants to match.** PIQ 09 §6 says a ±1% move on the discount rate
  or ±0.5% on terminal growth changes the value "by 20% to 30%". The grid **measures** it and reports what it measured; it
  must not be tuned to hit the document's range.

## Decisions to take on day one

1. **The calculators' input shape.** One `ValuationMethodInputs`-style record carrying the aggregates, the three scenarios'
   authored values, the set-level values, the cohort medians and the share count — or one record per method? Recommendation:
   **one shared record**, so a method cannot quietly read a parameter another method does not see, and so `WAVE-4.5` can
   compose four results from one input object.
2. **What a sensitivity cell means when `r ≤ g_term`.** Recommendation: the cell is an **absence with its reason**, and the
   grid's spread is computed over the cells that produced a value — the count travels with the spread.
3. **Whether `WI-0247` splits** — decide before `WI-0246` ends, not at the close.
4. **The multiples' metric discipline.** The authored cohort carries one median per metric. Recommendation: the multiple
   method uses the median **of its own metric** (P/E with P/E, P/FFO with P/FFO, EV/EBITDA with EV/EBITDA) and refuses when
   that metric has no median, rather than pooling metrics.

## Verified commands

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug      # the suites run the Debug output
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.88
# then bump compose.hosted.yaml's pinned tag to 3.3.88, or the container keeps running the previous image:
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Invoke-HostedSmokeTest.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin
pwsh -File tools/Verify-SessionSeam.ps1
```

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag.** Building `3.3.88` and recreating the container without editing the pin runs
  the **previous** image — the new route answers `404 No API route matches this path`, which reads like a routing bug and is
  a stale image. Found in `WAVE-4.3`; check `docker inspect piq-hosted-api --format "{{.Config.Image}}"` after any recreate.
* **`dotnet ef` with `--no-build` uses the Debug output**, so after editing only Release it reports pending model changes
  that are not pending. Build Debug first, or drop `--no-build`.
* **A `ValidationProblem` body arrives as bytes** in `Invoke-WebRequest` (`application/problem+json`): decode
  `[Text.Encoding]::UTF8.GetString($r.Content)` before `ConvertFrom-Json`, or `errors` reads as null and the refusal looks
  like a silent failure.
* **`ApplyDefaultDecimalPrecision` skips `decimal?`**, so a nullable decimal lands as `decimal(18,2)` unless it declares
  `HasPrecision` explicitly. (The non-nullable ones are covered by `SqlServerModelTests`; the nullable ones are not.)
* **`atMost` without `atLeast`** in a render assertion defaults `atLeast` to 1, so an "absent" assertion fails on the
  correct result. Always write both.
* **A scripted string replace can hit more than one wave.** `WAVE-4.3`'s repair closed nine sections that had inherited
  `WAVE-4.17`'s status line, and the session-plan row had a literal `` `n `` in it. Prefer the `edit` tool with a unique
  anchor, and re-read the section afterwards.
* **The scheduler spends the developer allowance** before an operator can act; probe with
  `Refresh__Subscription=Professional`.
* A Razor attribute with nested double quotes must use **single-quoted** attributes.
* **A plain `@bind` listens to `change`, not `input`.** A control that must react per keystroke says `@bind:event="oninput"`;
  anything driving a `@bind` field from a script must dispatch **both** `input` and `change`, and should wait for the
  dependent button to become enabled before clicking it. Found in `WAVE-4.16-Refinement` (the first render run failed
  `no-group`, and the failure looked like a missing group rather than a disabled button).
* **`[InlineData(null)]` crashes the in-process runner.** xunit binds a lone `null` to the `params object[]` itself, so the
  row is a null array and `tools/piq-test-runner` throws a `NullReferenceException` while *reporting* the failure
  (`Program.cs:108`) instead of naming it. Write a separate `[Fact]`. Found in `WAVE-4.16-Refinement`.
* **`String.Replace` in a PowerShell edit replaces every occurrence.** A one-line anchor that appears twice in
  `Invoke-ClientRenderCheck.ps1` duplicated an entire route block and corrupted a neighbouring assertion; prefer the `edit`
  tool with a unique anchor, and parse the script (`Parser::ParseFile`) afterwards.

## Definition of Done

Every item `DONE` with evidence in `backlog-index.md`; unit facts for each method's arithmetic, each absence and each grid
cell; the four methods compute on the live record for at least one ticker with a recorded set (say which, with the numbers);
build **0/0**; both suites green; smoke and render unchanged and recorded; `current-handoff.md` plus a history row;
`Verify-SessionSeam.ps1` exit 0; and **`WAVE-4.5` unblocked** with four results and their absences to compose.

**No migration is expected.** If one becomes necessary, it is `Significant`, it needs its own decision, and it is the
`14th` (both stores stood at **13** on 2026-12-13).

## First three moves

1. Read `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.2–3.5 (the arithmetic and its conditions), §3.6
   (the spectrum the composite will use) and `docs/handoff/Wave-4-3.md` (what the set now carries).
2. Write the day-one decision (`DEC-180`) for the calculators' input shape, the absence convention and the sensitivity
   cell's meaning — **before** the first calculator.
3. Build `WI-0245` only: `DiscountedCashFlowCalculator` plus its sensitivity grid and its unit facts (including a
   hand-computed example), then stop, commit, and record the numbers before `WI-0246`.
