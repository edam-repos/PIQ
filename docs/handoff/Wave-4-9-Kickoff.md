# Wave Kickoff · `WAVE-4.9` — The Cup and the Handle

**Session**: `Session: Stage-4-Wave-4.9` · **Tier**: **`P2` analytics and a read route** — no schema, no provider call, no
package, no new capability · **Status**: `PROPOSED`, ready to open · *Opened by `DEC-175`*, which admits pattern-based analytics
as the updated PIQ 09 §3.5 defines them.

## Why this wave, and what it inherits

`WAVE-4.8` closed with the platform able to say what changed between two recorded answers and to quote a third party's target
without absorbing it. This wave adds a method that is **not a valuation**: it measures a consolidation shape over the recorded
bars and reports a **state**, the geometry and the projections. The document's own boundary rule is the design constraint —
*pattern-based signals must never replace fundamental valuation*: the pattern says **when**, the fundamentals say **whether**.

What it inherits: the recorded bars (`TradeBar`, 1 179 for `AMZN` in the `WAVE-3.55` probe; 1 237 for the render subject), the
rule that every tolerance is named with its source, the pure-calculator pattern the four valuation methods already follow
(`DEC-181`), and the boundary that keeps a shape out of the composite.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0257` | The cup-and-handle rule set, with every tolerance attributable | One immutable rule set: the four document numbers exactly as the document states them (handle retraces **⅓–½** of the depth, breakout volume **≥ +40%** over the 50-session average, stop distance **5–8%**, target **pivot + depth**) and every tolerance the document leaves open (depth floor, minimum sessions, rim symmetry, U-shape, prior uptrend, handle length, declining-volume ratio) carrying its **source** — `document` or `platform`. An identity and a content fingerprint travel with it; overriding one tolerance changes the fingerprint and the answer names every value actually used |
| `WI-0258` | The detector: a state, the geometry, and the first condition that failed | A pure detector over recorded sessions returning `CupForming`, `HandleForming`, `PivotCleared` or `NotAPattern` with the **first** condition that failed, and the geometry measured (rims, bottom, depth, handle low and length, pivot). A window shorter than the rule set's minimum is a **named absence**, not `NotAPattern`. Every detection carries the rule-set identity and a fingerprint of the bars it read |
| `WI-0259` | The projections and the boundary | `GET /api/opportunities/{id}/technical/cup-and-handle` (`Opportunity.Read`): the state, the geometry, the projections (target = pivot + depth; stop distance = `(pivot − handle low) ÷ pivot`, reported out of band rather than adjusted), the breakout volume ratio, the rule set and the fingerprint. **200/404/401**; the composite calculator's signature **cannot** take a pattern — the boundary is structural |

## What exists (do not rebuild)

| Piece | Where | State |
| :--- | :--- | :--- |
| The recorded sessions | `IOpportunityBarRepository.ReadRecentAsync` / `ReadAll`, `TradeBar` | bars with `Open/High/Low/Close/Volume`, recorded by ingestion; `RecordedBarSeries` already serves technical reads |
| A pure-calculator precedent | `src/PIQ.Domain/Analytics/` (`DiscountedCashFlow`, `PeerMultiples`, `ValuationSpectrum`) | one input record in, one model out, no clock and no I/O — the shape this wave follows |
| The rule-set precedent | `ValuationAssumptionRules` + the `WAVE-4.7` grid's rule-set identity | a versioned, fingerprinted rule set whose identity travels in every answer |
| The route and contract pattern | `ValuationEndpoints`, `PiqApiClient`, `ValuationContracts`, the render gate | a read route under `Opportunity.Read`, a client contract with a parity fact, and render assertions |
| The design | `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.9 | the geometry table, every tolerance and its source, the four states, and *what it may never do* |

## Binding constraints

* **No signal, no confirmation, no recommendation** (`DEC-111`, `DEC-173`). A state is served with the measurement that
  produced it; a field is named `PivotCleared`, never *buy*; the stop is a **distance**, never an instruction.
* **The pattern never enters the valuation.** It cannot raise, lower or enter the composite; a unit fact asserts the
  composite's signature cannot take one, and the two routes read different services.
* **Every tolerance is attributable.** The document's own wherever it gives one, the platform's wherever it does not, and the
  answer names the values actually used.
* **No window, no pattern.** A short record is a named absence, not `NotAPattern`.
* **Pure.** No clock, no provider, no I/O inside the detector; the window and the rule set are passed in.
* **No package.** The chart overlay is `WAVE-4.10`'s, and it will be hand-drawn over the existing chart (`DEC-063`, `DEC-132`).

## Configuration & secrets

None.

## Decisions to take on day one

1. **The rule set's home and shape.** Recommendation: `CupAndHandleRuleSet` in `PIQ.Domain.Analytics` with an identity, a
   version and a fingerprint, and every tolerance a named value with its source — the `WAVE-4.7` grid's posture.
2. **The window.** Recommendation: a fixed default window (the document's shape implies weeks) with the minimum stated in the
   rule set, and a window the caller may narrow but not below the minimum.
3. **What `CupForming` and `HandleForming` mean exactly.** Recommendation: the geometry measured so far plus the next condition
   that is not yet satisfied, so a reader sees progress rather than a bare state.
4. **Where the route lives.** Recommendation: `/api/opportunities/{id}/technical/cup-and-handle` as the backlog states, under
   `Opportunity.Read`, in its own endpoints file so the valuation surface stays untouched.
5. **The boundary's proof.** Recommendation: the composite calculator takes `ValuationMethodInputs` only (it already does), and
   a reflection fact asserts no valuation calculator type references the pattern's types.

## Verified commands (run in `WAVE-4.8`, 2026-12-14)

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false   # 0/0
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit              # 1063 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration       # 243 passed / 0 failed
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin    # 23 routes / 166 assertions
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst  # 21 routes / 115 assertions
pwsh -File tools/Invoke-HostedSmokeTest.ps1                # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                    # 7 checks
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.98 # then bump compose.hosted.yaml's pin and force-recreate api
```

**No migration is expected.** The schema is **16** migrations / **55** tables on both stores. If storage is needed, it is its
own decision and migration **17**.

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag.** Re-pin and `--force-recreate api`; the container has no healthcheck, so use
  `docker ps` and `docker inspect … {{.Config.Image}}`.
* **A boolean `data-*` attribute renders `True`, not `true`** — write it through a condition or assert the rendered string.
* **`[InlineData(null)]` crashes the in-process runner** — write a separate `[Fact]`.
* **A plain `@bind` listens to `change`, not `input`.**
* **A test that reads "today" depends on every other suite run that day** (`WI-0289`) — fix a probe instant.
* **No inline styles, no invented colours, one definition per control** (`PIQ-08-UI-Styling-Standard.md`).
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor.
* **The bars are recorded data, not a fixture.** A detector test builds its own series by hand; an integration fact reads the
  seeded record and names the window it read.

## Definition of Done

`WI-0257`, `WI-0258` and `WI-0259` `DONE` with evidence in `backlog-index.md`; unit facts for each state over a hand-built
series, each failing condition named, a short window as a named absence, the target exactly `pivot + depth`, the stop out of
band reported as such, and the composite's signature unable to take a pattern; integration facts for the route (200/404/401,
the geometry and the fingerprint on the seeded record); Release **0/0**; both suites green; render/smoke/seam recorded; a
`DEC-187` for the day-one questions; `current-handoff.md`, a history row and a closure record; and `WAVE-4.10` (the chart
overlay) unblocked.

## First three moves

1. Read `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.9 and the backlog's three items; decide the rule
   set's shape and the window (§ Dec 1–2).
2. Write `CupAndHandleRuleSet` and the **failing** unit facts first: a V-shaped base, a handle retracing 60%, a handle on rising
   volume, a short window — each must name the condition it failed.
3. Build the detector, then the route, then the boundary fact; run the render gate only when a surface reads it (`WAVE-4.10`).
