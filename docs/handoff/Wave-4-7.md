# Wave Record · `WAVE-4.7` — The Valuation Surface

**Session**: `Stage-4-Wave-4.7` (2026-12-14, `WI-0252`, `WI-0253`, and the discovered `WI-0290`) · **Status**: `DONE` ·
**Tier**: **`P3` surface work** — no table, no migration, no package · **Decisions**: `DEC-035`, `DEC-131`, `DEC-063`,
`DEC-185`

## The wave

`WAVE-4.5` and `WAVE-4.6` made the platform able to say what a company is worth to the analyst's own assumptions, what the
maximum price is at the margin they authored, and what plan they meant to follow. None of it was visible in the browser. This
wave is the reading surface: the thesis workbench's valuation zone and the opportunity detail page's compact block, plus the
render evidence that proves they paint (`DEC-131`).

The constraint that shaped it is `DEC-035`: **the client binds what the server recorded and computes nothing.** One number the
panels needed was not on any route — the discounted cash flow's nine-cell sensitivity grid, which `WAVE-4.4` computed and the
assessment row does not store. The wave served it rather than dropping the assertion or computing it in the browser: `WI-0290`,
found while designing the panel and delivered here.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `PiqValuationPanel` (`src/PIQ.Client.Wasm/Shared/PiqValuationPanel.razor`) | The workbench zone: the recorded spectrum as one row per scenario with every method's reading, weight and value; the composite and weighted value; the margin arithmetic with the last close and the distance as a direction word; the range strip as a hand-written SVG; the nine-cell grid; the ladder or the instalment terms with the stored not-an-order statement; the provenance footer; the disclosure. It derives nothing |
| The assumption form | Gated on `Thesis.Modify`: every field seeded from the recorded set, one Save posts the whole version through `POST …/valuation/assumptions` and re-reads the surface. An account without the capability is offered no form and is told which one it needs (`WI-0200`) |
| `OpportunityDetail`'s block | The base composite, the maximum price at the recorded margin, the last close and the distance, with the disclosure and a link to the workbench — or the named absence naming the capabilities that would produce one |
| `ValuationSensitivityModel` + the read (`WI-0290`) | The base case's nine cells, derived on read from the record and **the set version the assessment names** — never the current set's, never the browser — with the four single-input moves and the sentence that reports what was measured |
| `PiqApiClient` + contracts | Five reads/writes and a contracts file mirroring every served field, with a parity fact over eight types so a server field cannot be silently dropped |
| The render gate | Two new routes (`workbench-valuation`, `detail-valuation`) and the fixture that seeds a set, an assessment and a plan through the platform's own routes |

## The live numbers

On the hosted subject (`AAPL`, fixture statements and bars): an assessment at set version **4**, weighted value **150.3602**,
base composite **149.3989**; the grid's nine cells with the base cell equal to the recorded discounted cash flow; a recorded
plan of three rungs at 20 / 25 / 30% off that value with allocations 33 / 33 / 34, and a last close of **106.50**.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **1054 passed / 0 failed** (1051 before; 3 new contract facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **240 passed / 0 failed** (the maximum-price read fact extended with the grid's nine cells and the base-cell identity) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **23 routes / 162 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst` | **21 routes / 111 assertions**, exit 0 (no form; the capability named) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0, on image `piq/webapi:3.3.96` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **none** — the schema stays at **15** migrations / **55** tables on both stores |
| Image | **`piq/webapi:3.3.96`**, id `sha256:f985ba36…`, **158 966 330 B**; `compose.hosted.yaml` re-pinned and the container recreated |

## Finding recorded, not tuned

The first image (`3.3.95`) **failed its own new assertion**: the grid's base cell rendered `data-base="True"` because Blazor
writes a `bool` attribute in its invariant form, so the gate's `[data-base=true]` selector found nothing. The attribute is now
written lower-case and `3.3.96` carries the fix. This is the wave's own trap, caught by the instrument the wave was adding —
the same way `WAVE-4.5`'s gate found `WI-0289`.

## Residual

* **The grid's base cell moves with the record.** It is derived from the current aggregates and the named set version; the
  integration fact proves the two agree on the seeded record, and the panel labels the grid as derived. A statement refilled
  between the assessment and the read is the case that would move it, exactly as the maximum price's distance moves with the
  close.
* **The form authors a whole version.** The route replaces the set and supersedes the current one (`DEC-179`); the panel seeds
  every field from the record but offers no edit of a superseded version.
* **The strip is geometry.** Marker positions are proportions over recorded numbers — the rule `PiqHealthGauge` follows — not a
  band the platform derived.
* **The board and the workbook are not here.** `WAVE-4.11` and `WAVE-4.12` read the same routes; this wave proves two surfaces.
* **The render fixture is a fixture.** The hosted subject's statements and bars are fixture rows (`DEC-118`), seeded by
  `tools/Seed-RenderFixture.ps1`; `down -v` destroys them.

## Next

`Session: Stage-4-Wave-4.8` — `WAVE-4.8`, `WI-0254` (what changed, and what did not) and `WI-0255` (the external figure stays
external). Seed: [Wave-4-8-Kickoff.md](Wave-4-8-Kickoff.md). It inherits two recorded assessments to compare and a served
valuation surface to place the external figure beside.
