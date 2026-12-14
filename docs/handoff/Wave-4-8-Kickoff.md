# Wave Kickoff · `WAVE-4.8` — What Changed, and What Did Not

**Session**: `Session: Stage-4-Wave-4.8` · **Tier**: **`P3` analytics and surface, no table expected** · **Status**:
`PROPOSED`, ready to open

## Why this wave, and what it inherits

`WAVE-4.7` closed with the valuation visible: the workbench panel and the detail block render the recorded spectrum, the
maximum price with the distance, the sensitivity grid, the plan and the provenance, and the client computes nothing
(`DEC-035`). This wave is PIQ 09 §5.6 read literally: **reassess when the business changes, not when the price moves** — which
is only possible if the platform can say what changed between two recorded answers — and §6's critique turned on the platform
itself: a third-party figure stays external.

The only wave in Stage 4 that can be dropped without breaking a predecessor. That means the boundary is cheap to respect:
two items, no table, and no alert.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0254` | What changed, and what did not | A comparison of two recorded assessments: the inputs that moved (a new period, a new close, a dividend event, a refilled statement), the assumption version and the parameters that differ, and the price move that moved nothing — served under `Opportunity.Read` and rendered. A re-run with no input change and no new set says **"nothing changed"** explicitly. **No notification, no alert, no signal** |
| `WI-0255` | The external figure stays external | Where `MarketStatistics.TargetPrice` is present, the read serves it **labelled external** with its source and date, in a field whose name says so; it never enters the composite; where it is absent the field is a **named absence**, never a zero; the panel shows it beside — never instead of — the platform's own arithmetic |

## What exists (do not rebuild)

| Piece | Where | State |
| :--- | :--- | :--- |
| The recorded assessments | `GET …/valuation`, `ValuationAssessments` table | each row names its set id **and** version, the composites, the weighted value, the evidence fingerprint (which covers the aggregates and the cohort but **not** the close), the per-method detail as `SpectrumJson`, the author and the instant. A re-run writes a new row |
| The buy arithmetic and the grid | the same read | maximum price per scenario with the distance as a word; the nine-cell grid derived from the set version the row names (`WI-0290`) |
| The inputs read | `GET …/valuation/inputs` (`Opportunity.Read`) | every input with value, status, as-of date, provenance or absence — the comparison's raw material |
| The authored set | `GET/POST …/valuation/assumptions` | current version, every version's audit line, `?version=N`; `ValuationAssumptionRules` is the pure validator |
| The surface | `PiqValuationPanel`, `OpportunityDetail`'s block, `ValuationContracts.cs`, the render gate | **23 routes / 162 assertions** as admin, **21 / 111** as analyst; the comparison and the external figure will be rendered in the same panel |
| The provider snapshot | `MarketStatistics` (`TargetPrice`, its date) | **effectively absent on this host** — the Yahoo quote endpoint answers 401 (then 429) (`WI-0208`), so the external figure is the named-absence path until a snapshot is recorded |

## Binding constraints

* **No alert, no notification and no signal** (`D9`, `DEC-111`). The comparison is a **read** over two recorded rows, not a
  watcher: nothing subscribes, nothing pushes, and no sentence says *act*, *now* or *signal*.
* **The platform recommends nothing.** A third-party target travels as *external*, with its source and date, and is never
  presented as the platform's own arithmetic (`DEC-173`).
* **The external figure cannot enter the composite.** A unit fact asserts the calculator path cannot read
  `MarketStatistics.TargetPrice` — the same shape as `WAVE-4.5`'s fingerprint exclusion.
* **Absence is a value.** No target → a named absence, never zero (`DEC-042`).
* **The client computes nothing** (`DEC-035`): the comparison and the external figure are served, and the panel binds them.
* **Price moves are not reasons to reassess.** The comparison must say that the close moved and that it changed no method; a
  reader should be able to see both facts at once.

## Configuration & secrets

None. The external figure is a recorded row, not a configuration value; no key is added.

## Decisions to take on day one

1. **What the comparison compares.** Recommendation: two recorded assessment rows by id (the latest and the previous, or two
   named ids), because the row already names the set version and the fingerprint, and comparing fingerprints answers "did any
   input move" exactly.
2. **What "moved" means.** Recommendation: the **evidence fingerprint** covers the aggregates and the cohort, so a difference is
   a moved input and an identical fingerprint is `nothing changed`; the **close** is compared separately because it is
   deliberately outside the fingerprint, and the comparison says the close moved and that it changed no method.
3. **How the set change is listed.** Recommendation: parameter by parameter (horizon, terminal growth, margin, weights, each
   scenario's probability/growth/discount/multiple/dividend growth), with the old and new value — never "the set changed".
4. **Where the external figure is served.** Recommendation: on the valuation read beside the maximum price, in a field named
   `ExternalTarget` (a name that says whose number it is), carrying its value, source and date, and `null` + reason when the
   snapshot holds none.
5. **Where the comparison is rendered.** Recommendation: the workbench valuation panel's footer, above the provenance, because
   that is where a reader asks "has anything moved since I last looked".

## Verified commands (run in `WAVE-4.7`, 2026-12-14)

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false   # 0/0
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit              # 1054 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration       # 240 passed / 0 failed
pwsh -File tools/Seed-RenderFixture.ps1                    # one fiscal year, bars, attribution, contracts
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin    # 23 routes / 162 assertions
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst  # 21 routes / 111 assertions
pwsh -File tools/Invoke-HostedSmokeTest.ps1                # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                    # 7 checks
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.97 # then bump compose.hosted.yaml's pin and force-recreate api
```

**No migration is expected.** The schema is **15** migrations / **55** tables on both stores. A comparison is a read over rows
that already exist; the external figure is a row that already exists. If either needs storage, it is its own decision and its
own migration (**16**).

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag.** Re-pin and `--force-recreate api`, or the container runs the previous image.
  The container has **no healthcheck**: use `docker ps` and `docker inspect … {{.Config.Image}}`.
* **A boolean `data-*` attribute renders `True`, not `true`** — Blazor writes a `bool` in its invariant form, and a render
  assertion that selects `[data-x=true]` fails for a reason the page never had (`WAVE-4.7`'s own gate caught it). Write the
  attribute through a condition, or assert the rendered string.
* **The render gate's subject is the first visible opportunity**, and its statements/bars are fixture rows seeded by
  `tools/Seed-RenderFixture.ps1` (SQL into the disposable container, `DEC-118`). A fresh store needs that seed before the
  valuation routes can draw.
* **The render gate owns exactly one fixture** — the group `Render fixture`; leave it empty.
* **`[InlineData(null)]` crashes the in-process runner** — write a separate `[Fact]`.
* **A plain `@bind` listens to `change`, not `input`.**
* **A test that reads "today" depends on every other suite run that day** (`WI-0289`): fix a probe instant.
* **No inline styles, no invented colours, one definition per control** (`PIQ-08-UI-Styling-Standard.md`).
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor.

## Definition of Done

`WI-0254` and `WI-0255` `DONE` with evidence in `backlog-index.md`; unit facts for the comparison (each moved input named with
its old and new value and date, a re-run with no change saying **nothing changed**, a set change listed parameter by
parameter, the external figure never entering the composite); integration facts on the real store (two recorded assessments
compared, the absent target as a named absence); the surface rendered with the render gate's numbers and a PNG per route; no
notification, alert or signal anywhere in the payload; Release **0/0**; both suites green; smoke and seam recorded;
`current-handoff.md`, a history row and a closure record; and **`WAVE-4.9`** (the cup and the handle) unblocked.

## First three moves

1. Read `docs/handoff/Wave-4-7.md` (what the surface serves now) and `docs/validation/validation-index.md`'s `WAVE-4.7`
   section, then decide the comparison's shape and where the external figure sits (decisions 1–5 above).
2. Build the comparison in the domain as a **pure function over two recorded payloads**, with hand-checked examples: a moved
   aggregate, a moved set parameter, a pure price move that changes no method, and an identical pair saying *nothing changed*.
3. Serve it and the external figure, render them in the panel, and run the render gate — the gate has a new trap of its own now
   (the boolean attribute), so assert the rendered string explicitly.
