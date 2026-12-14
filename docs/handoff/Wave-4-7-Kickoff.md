# Wave Kickoff · `WAVE-4.7` — The Valuation Surface

**Session**: `Session: Stage-4-Wave-4.7` · **Tier**: **`P3` surface work, no table and no migration expected** · **Status**:
`PROPOSED`, ready to open

## Why this wave, and what it inherits

`WAVE-4.6` is closed. The platform now serves the whole of PIQ 09's decision as recorded facts: the spectrum and its weighted
value (`WAVE-4.5`), the maximum price at the authored margin with the last close and the distance beside it, and the staged
plan — a tranche ladder or an instalment schedule — as an immutable row that states in its own field that it is not an order
(`DEC-185`). None of it is visible in the browser yet. This wave is the surface where it is read: the thesis workbench and the
opportunity detail page, plus the render evidence that proves the panels paint (`DEC-131`).

The client **binds what the server recorded and computes nothing** (`DEC-035`). That is the constraint that decides this wave:
if a number is not on a route, the panel does not derive it.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0252` | The valuation panels | On the thesis workbench (`/workbench/thesis/{id}`): the assumption form (gated), the method × scenario table, the range strip, the sensitivity grid, the composite, the margin arithmetic, the tranche ladder and the provenance footer; on the opportunity detail page (`/opportunities/{id}`): the compact block (composite base, maximum price at the recorded margin, last close) or a named absence pointing at the form, with a link to the workbench. The client computes no valuation arithmetic, the disclosure travels to the panel, and the range strip is a hand-written SVG over the theme tokens |
| `WI-0253` | The surface's evidence | The render gate's evidence for the two panels — the workbench valuation route and the detail block, assertions over the table's rows, the strip, the grid's nine cells, the margin line, the ladder and the footer, the analyst's read-only form with the capability named, and a PNG per route (`DEC-131`) |

## What exists (do not rebuild)

| Piece | Where | State |
| :--- | :--- | :--- |
| The recorded assessment **and** the maximum price | `GET /api/opportunities/{id}/valuation` (`Opportunity.Read`) | serves the spectrum, the per-method detail, the maximum price at the recorded weighted value **and** per scenario, the distance (amount, percentage, direction word), the bands as text and the disclosure. `ValuationAssessmentService.GetAsync` |
| The authored set | `GET …/valuation/assumptions` (`Opportunity.Read`), `POST` (`Thesis.Modify`) | current version, every version's audit line, `?version=N`, the named absence |
| The inputs and the cohort | `GET …/valuation/inputs`, `GET …/valuation/cohort` | every fact with its provenance or absence; the peer multiple and its median |
| The plan | `GET`/`POST …/valuation/plan` (`Opportunity.Read` / `Thesis.Modify`) | the latest plan or the named absence; the not-an-order statement as a field |
| The styling standard | `docs/architecture/PIQ-08-UI-Styling-Standard.md` | **read it before touching a form, panel or window**: 32 tokens, one control rule, the window and tab shells, the bounded-list patterns, the render-gate rules |
| The panel gate | `src/PIQ.Client.Shared/Panels/PiqPanelCatalog.cs` | six registered panels; a panel that must be hidden is gated here, never with CSS |
| The render gate | `tools/Invoke-ClientRenderCheck.ps1` + `tools/client-render-check/check.mjs` | **21 routes / 147 assertions** as admin, **19 / 104** as analyst; one fixture group (`Render fixture`) |
| The client's read surface | `src/PIQ.Client.Shared/PiqApiClient.cs` | **no valuation read yet** — this wave adds the read(s) it binds, and nothing else |

## Binding constraints

* **Client-side arithmetic is forbidden** (`DEC-035`). A contract fact asserts the client's valuation surface has no arithmetic —
  the panels bind the served payload. A number the panel needs but no route serves is a **server** addition, logged as its own
  item, not a client calculation.
* **The sensitivity grid is not on the route today.** `SpectrumJson` records each method's value, label and weight; the DCF's
  nine-cell grid was computed at `WAVE-4.4` and is **not** in the assessment row. Decide on day one: serve the grid from the
  assessment read (a small server addition, possibly a `PROPOSED` item of its own) or draw only the recorded readings and mark
  the grid absent with its reason. Do not compute it in the browser.
* **Gated authoring, named capability** (`WI-0200`'s precedent): an account without `Thesis.Modify` sees the table and the
  form's **absence with the capability named**, never a disabled control.
* **The disclosure travels to the panel** — the maximum price's sentence and the plan's not-an-order statement are rendered as
  text, not paraphrased away.
* **No package.** The range strip is a hand-written SVG over the theme tokens (`DEC-063`, `DEC-132`); the publish gains nothing.
* **Bounded lists and one definition per control** (PIQ 08 §0, §7): the method × scenario table is a compact table, the ladder a
  bounded list; every field is `.piq-input`, every button `.piq-button` with one `.piq-button-primary` per pane.
* **States are written**: empty, loading, refused (the platform's own words, with the parameter or capability named) and
  read-only. A blank box is a defect.
* **The platform recommends nothing** (`DEC-111`, `DEC-173`): the panel never labels a price a target, a signal or a rating.

## Configuration & secrets

None. The client reads `PiqApi:BaseAddress` from `wwwroot/appsettings.json`; the image rewrites it to `/` (`DEC-124`). No key,
no token and no value is added by this wave.

## Decisions to take on day one

1. **Where each piece lives.** The workbench is the full panel (the analyst's own assumptions are already there); the detail
   page is the compact block. Recommendation: one shared component per reading (table, strip, ladder) rendered by both, with the
   detail block a composition of the compact ones.
2. **How the panel is registered.** The workbench panel may need a `PiqPanelCatalog` key if its visibility is gated
   (`WAVE-4.17`'s registry, not CSS). Recommendation: register `valuation.workbench` only if the panel must ever be hidden;
   otherwise it is always rendered and needs no key.
3. **The sensitivity grid** (the sharpest): serve it or mark it absent. Recommendation: serve it — the recorded DCF already
   computed it, and a panel that says "not recorded" about a number the platform did compute is worse than a small server
   addition. If it is served, log the server field as its own item and record it in `backlog-index.md`.
4. **The assumption form's write.** It is `Thesis.Modify` and already has a route; the panel either hosts the form or links to
   the workbench's existing editor. Recommendation: host it in the panel, reusing the existing edit shape, because a reader who
   sees a number wants its inputs in the same place.
5. **What the analyst sees.** The table, the margins and the ladder are reads; the form's absence is the capability sentence.
   Recommendation: exactly that, with the sentence naming `Thesis.Modify` (`WI-0200`).

## Verified commands (run in `WAVE-4.6`, 2026-12-14)

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false   # 0/0
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit              # 1051 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration       # 240 passed / 0 failed
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin   # 21 routes / 147 assertions
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst # 19 routes / 104 assertions
pwsh -File tools/Invoke-HostedSmokeTest.ps1                # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                    # 7 checks
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.95 # then bump compose.hosted.yaml's pin and force-recreate api
```

**No migration is expected.** The schema is **15** migrations / **55** tables on both stores today; if a server field is added,
it is its own migration (**16**) and both counts are recorded again.

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag** — building and recreating without editing the pin runs the previous image.
  `docker inspect piq-hosted-api --format "{{.Config.Image}}"` is the check; the container has **no healthcheck**, so use
  `docker ps`.
* **The render gate needs the host serving the client** and drives a real browser; a missing browser is exit **2**, a failed
  route exit **1**. A style claim without a measurement in the gate is not evidence (`DEC-131`).
* **The render gate owns exactly one fixture** — the group `Render fixture`; leave it empty.
* **A plain `@bind` listens to `change`, not `input`** — a render script that types into a field and reads the model needs the
  input event.
* **`[InlineData(null)]` crashes the in-process runner** — write a separate `[Fact]`.
* **No inline styles and no invented colours** — tokens only, both palettes, or `PiqThemeContractTests` will not know the colour.
  A control with no rule renders as a browser rectangle (`WI-0287`).
* **A test that reads "today" depends on every other suite run that day** (`WI-0289`): fix a probe instant.
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor.
* **The in-process test runner executes the built assembly** — build Debug first and read the printed build timestamp.

## Definition of Done

`WI-0252` and `WI-0253` `DONE` with evidence in `backlog-index.md`; the panels render from recorded values only (a contract
fact asserts no valuation arithmetic in the client); the analyst sees the table and the form's absence with `Thesis.Modify`
named; the range strip is hand-written SVG and the publish carries no new package; the provenance footer names each input's
source and as-of date; the disclosure travels to the panel; the render gate records the two routes with the assertion count and
a PNG per route; Release **0/0**; both suites green; smoke and seam recorded; `current-handoff.md`, a history row and a
closure record; and **`WAVE-4.8`** (whatever the next valuation item is) unblocked.

## First three moves

1. Read `docs/architecture/PIQ-08-UI-Styling-Standard.md` and `docs/handoff/Wave-4-6.md` (what the routes serve, and what the
   plan records), then `docs/handoff/Wave-4-7-Kickoff.md`'s decision 3 — the sensitivity grid is the one piece not yet served.
2. Add the client read(s) the panel binds (`PiqApiClient`), with a contract fact that no arithmetic lives in the client, and
   decide the grid: serve it or mark it absent.
3. Build the workbench panel first (the full one), then the detail block, then the render evidence — and run the render gate
   after each, because a style claim is a measurement.
