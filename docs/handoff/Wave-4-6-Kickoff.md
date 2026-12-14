# Wave Kickoff · `WAVE-4.6` — The Buy Arithmetic and the Staged Plan

**Session**: `Session: Stage-4-Wave-4.6` · **Tier**: **`Significant`** (a new recorded table and **migration 15**, against **14**
applied today) · **Status**: `PROPOSED`, ready to open

## Why this wave, and what it inherits

`WAVE-4.5` is closed. The platform now holds a recorded spectrum: three scenario composites, a probability-weighted value, the
dispersion, the range, the base-case disagreement and the liquidation floor beside it — each row naming the assumption-set
version and the evidence fingerprint it was computed from, and never rewritten (`DEC-184`).

What does not exist is the arithmetic that turns that number into a decision **the analyst owns**: the margin of safety, the
maximum price per scenario and for the weighted value, the distance from the last recorded close, and the staged plan — a
tranche ladder or an instalment schedule — as a record of intention. PIQ 09 §5.4 and §5.5, and §2's methods as arithmetic over
authored numbers.

**Note the updated document moved Step 5.** §5.5 is now *pattern-based entry timing* (delivered in `WAVE-4.9`/`WAVE-4.10`); the
execution tactics survive as §2's methods only, no longer as the workflow's step. This wave delivers the **plan**, not the
execution: no order, no broker, no fill, no position (`D9`).

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0250` | The margin of safety and the maximum price | The maximum price equals `composite × (1 − margin)` to the served precision, per scenario and for the weighted value, with the last recorded close and the distance beside it **labelled a distance**; the margin is authored, a margin outside `(0, 1)` is a 400, and the document's 10–15% / 25–35% bands are **guidance text in the form**, never a default; every answer says the number is the multiplication of the analyst's own inputs and that the platform recommends nothing |
| `WI-0251` | The staged plan: tranches and instalments, never an order | One immutable `ValuationExecutionPlan` row: the ladder (allocation percent at a price level) or the instalment terms (amount, cadence, count), validated (allocations sum to 100%, prices positive and strictly descending, a named cadence, a positive count), attributed, and carrying the *not an order* statement **as a field** |

## What exists (do not rebuild)

* `ValuationAssessment` and `ValuationAssessmentService` (`WAVE-4.5`): the recorded spectrum, its weighted value, its floor and
  its fingerprint. `GET …/valuation` serves it; `POST …/valuation/assessment` records a new one.
* `ValuationAssumptionSet` (`WAVE-4.3`): the authored margin of safety (`[0, 1)`), the preferred equity and intangibles, and the
  supersede-never-edit posture with the filtered unique index that makes one current set per opportunity the database's rule.
* The absence convention (`DEC-042`, `DEC-181`), the immutability posture (`DEC-179`), the audit shape (`DEC-115`).
* The precedent for a plan-shaped record: nothing yet — this is the first table whose row is an **intention** rather than a
  measurement. Say so in the entity's own documentation.

## Binding constraints

* **No order, no broker, no fill, no position** (`D9`). There is no execution path and no client; a replayed fill belongs to the
  backtest engine (`DEC-103`, `DEC-105`), not here. A unit fact should assert that no type in the plan path references a broker,
  an order or a fill.
* **The maximum price multiplies a recorded composite by an authored margin.** The platform chooses neither number. The
  document's bands (10–15%, 25–35%) are guidance text, not a default (`DEC-111` amended for valuation only).
* **The last close is a stated fact and the distance is arithmetic** — described as a distance, **never** as a signal. The
  `WAVE-4.5` fingerprint deliberately excludes the close; the plan row records the close **it** used, so a later session does
  not silently re-price a recorded plan.
* **The plan is re-recorded, never edited**, like every other record in this stage: a new plan is a new row naming the assessment
  and set it was built from.
* **Migration 15.** The count is **14** on both stores today (development **54** tables, hosted **54**). Record **both** counting
  conventions after applying it — and check for Hangfire's tables before assuming a difference (they are absent today).
* **A `decimal?` gets no precision from the convention.** Declare `HasPrecision` on every new decimal, nullable or not.

## Decisions to take on day one

1. **Whether the maximum price is one number or a scenario each.** Recommendation: the **weighted value's** maximum price is the
   headline, and each scenario's is served beside it — a reader who wants the bear-case entry price should not have to derive it,
   and a single number would hide that the bear case's entry is much lower.
2. **Where the "distance" stops being arithmetic.** Recommendation: it is `(maximum price − last close) / last close`, served
   with the direction **named as a word** (`above` / `below`) and never as an adjective like *cheap* or *expensive*.
3. **The plan's shape.** Recommendation: **two shapes in one table** with a discriminator (`Tranches` | `Instalments`), because a
   reader compares them and a second table would duplicate the attribution, the validation and the not-an-order statement.
4. **Whether the ladder's prices are absolute or discounts off the weighted value.** Recommendation: **both, authored** — the
   workbook's 20/25/30% discounts are the way an analyst thinks, and the absolute price is what the record must state; the row
   stores the discount and the price **and** a unit fact proves the price is the weighted value less the discount.
5. **What the plan names.** Recommendation: the assessment id, the set id and version, the weighted value and the close it used
   — so a plan whose inputs have moved is visible without re-deriving anything.

## Verified commands

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
dotnet ef migrations add WAVE46_ValuationExecutionPlans --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.94
# then bump compose.hosted.yaml's pinned tag to 3.3.94, or the container keeps running the previous image:
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Invoke-HostedSmokeTest.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin
pwsh -File tools/Verify-SessionSeam.ps1
```

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag** — building a new one and recreating without editing the pin runs the previous
  image. Check `docker inspect piq-hosted-api --format "{{.Config.Image}}"`. The container has **no healthcheck**, so
  `{{.State.Health.Status}}` fails to render; use `docker ps`.
* **`dotnet ef` with `--no-build` uses the Debug output** — build Debug first after a model change, and record **both** migration
  counts (`__EFMigrationsHistory` and `sys.tables`).
* **A `decimal?` gets no precision from the convention** — declare `HasPrecision` on every new decimal, nullable or not.
* **`[InlineData(null)]` crashes the in-process runner** — write a separate `[Fact]`.
* **A plain `@bind` listens to `change`, not `input`** (a render-script trap if a page is touched).
* **The integration store is shared and a day's window is a trap** (`WI-0289`): a test that reads "today" is a test that depends
  on every other suite run that day. Fix a probe instant instead.
* **The render gate owns exactly one fixture** — the group `Render fixture`; leave it empty.
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor.

## Definition of Done

`WI-0250` and `WI-0251` `DONE` with evidence in `backlog-index.md`; unit facts for the maximum price against a hand-computed
example, the margin refused outside `(0, 1)`, the bands as text, the distance labelled, and the plan's validations (allocations
summing to 100%, descending prices, a named cadence, no broker/order/fill type in the path); integration facts that record a plan
on the real store and read it back, and that refuse a 90% plan and an unknown assessment; migration **15** applied on both stores
with both counts; Release **0/0**; both suites green; smoke, render and seam recorded; a `DEC-185` for the day-one questions;
`current-handoff.md`, a history row and a closure record; and **`WAVE-4.7`** (the panels) unblocked with a recorded maximum price
and plan to draw.

## First three moves

1. Read `docs/handoff/Wave-4-5.md` (what the assessment row holds, and what it deliberately does not) and
   `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.7–3.8.
2. Write the day-one decision (`DEC-185`) for the maximum price's shape, the distance's wording, the plan's two shapes and what
   the plan names — **before** the calculator.
3. Build `WI-0250` only: the arithmetic and its hand-computed facts, then stop, commit and record the numbers before the table.

