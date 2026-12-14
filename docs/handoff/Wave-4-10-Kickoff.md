# Wave Kickoff · `WAVE-4.10` — The Pattern on the Chart

**Session**: `Session: Stage-4-Wave-4.10` · **Tier**: **`P3` surface** — no package, no client-side arithmetic (`DEC-035`) ·
**Status**: `PROPOSED`, ready to open

## Why this wave, and what it inherits

`WAVE-4.9` closed with the shape measured and served: `GET /api/opportunities/{id}/technical/cup-and-handle` returns the state,
the geometry (rims, bottom, depth, handle, pivot), the projections, the rule set with every tolerance and its source, and a
fingerprint of the bars read. Nothing draws it. This wave draws exactly the points that were measured, over the bars they were
measured on — no package, no client arithmetic (`DEC-063`, `DEC-132`, `DEC-035`).

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0260` | The shape drawn over the bars it was measured on | `PiqPriceChart` gains an overlay that draws **exactly the points the detection served** — the two rims, the cup bottom, the handle's low, the pivot line and the projected target — only when a detection says so, labelled with the rule-set version and the state. No package, no client arithmetic, and the chart still follows the theme tokens |

## What exists (do not rebuild)

* The detection route and its payload (`CupAndHandleRead` / `CupAndHandleModel`): state, geometry, projections, rule set,
  tolerances, `BarsFingerprint`, `SessionsRead`, note and absence.
* `PiqPriceChart` (TradingView Lightweight Charts, vendored) and `js/piq-price-chart.js`: it already renders the recorded bars
  and follows the theme; the overlay is a new layer over the same series, not a second chart.
* The client's read pattern (`PiqApiClient` + a contract file + the parity fact) and the render gate.
* The styling standard: tokens only, no inline styles, one definition per control.

## Binding constraints

* **Bind, do not compute** (`DEC-035`): the overlay's points are the served geometry. A proportion that places a label is
  geometry over a recorded number, the rule `PiqHealthGauge` follows — a second calculation is not.
* **Only when a detection says so**: no detection, no overlay; a named absence is shown as text, not as a guess.
* **A state, not a signal**: the overlay never says buy, sell, target or confirmation; the projected target is labelled as the
  pattern's own and the stop as a distance.
* **No package.** The overlay uses the chart library already vendored and the theme tokens already defined.
* **The bar fingerprint travels to the panel**, so a reader can tell which series the shape was measured on.

## Configuration & secrets

None.

## Decisions to take on day one

1. **Where the overlay lives.** Recommendation: a layer inside `PiqPriceChart` fed by the served detection, so the chart has one
   owner and the page passes the detection in.
2. **What is drawn.** Recommendation: two rim markers, the bottom marker, a pivot line, the handle's low marker and the projected
   target line, each with a label carrying the rule set and the state — and nothing the detection did not serve.
3. **What is shown without a detection.** Recommendation: the named absence in the panel, no overlay, no placeholder shape.
4. **Where the panel is rendered.** Recommendation: the thesis workbench's valuation zone beside the surface (`WAVE-4.7`'s
   panel), because that is where a reader asks "is the shape there".

## Verified commands (run in `WAVE-4.9`, 2026-12-14)

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false   # 0/0
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit              # 1078 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration       # 246 passed / 0 failed
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin    # 23 routes / 166 assertions
pwsh -File tools/Seed-RenderFixture.ps1
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.99 # then bump compose.hosted.yaml's pin and force-recreate api
```

**No migration is expected.** The schema is **16** migrations / **55** tables on both stores.

## Known traps

* The pinned image tag; no container healthcheck.
* A boolean `data-*` attribute renders `True`, not `true`.
* The render gate's fixture is the first visible opportunity; the pattern needs a series long enough to measure (the hosted
  subject has 1 237 bars, so the window is satisfied), and a detection only renders when the record's shape qualifies — seed a
  qualifying series if the assertion needs one.
* `[InlineData(null)]` crashes the runner; a plain `@bind` listens to `change`, not `input`.
* Tokens only; no inline styles; a style claim needs a measurement in the render gate (`DEC-131`).

## Definition of Done

`WI-0260` `DONE` with evidence in `backlog-index.md`; the overlay draws the served points only (a contract fact or a render
assertion proves no client arithmetic); the absence path renders text and no overlay; the render gate records the route and the
overlay's assertions with a PNG; Release **0/0**; both suites green; smoke and seam recorded; `current-handoff.md`, a history row
and a closure record; and the stage's remaining waves (`4.11` the board, `4.12` the workbook) unblocked.

## First three moves

1. Read `docs/handoff/Wave-4-9.md` and the detection payload, then decide where the layer lives and what it draws.
2. Add the client read and the contract (with the parity fact), then the overlay fed only by the served geometry.
3. Run the render gate with a detection present and with an absence, and record both numbers.
