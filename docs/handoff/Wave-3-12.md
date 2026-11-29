# Wave Handoff Record · `WAVE-3.12` — The Diagnostics Panel Belongs to the Page

**Session**: `Stage-3-Wave-3.12` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

`DEC-129` gave every failure a home, but the home was an overlay: the diagnostics panel was `position: fixed` in the
bottom-right corner, `min(48rem, 96vw)` wide and stacked above the page. It covered the chart or table it was reporting
on and never joined the reading column. The human lead asked for the opposite: *"don't put the diagnostics panel floating
on the bottom or the right side, there should be an expandable panel so user can expand or collapse it as needed."*

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0181` | The diagnostics panel sits in the page and the reader expands it | `DONE` |
| `WI-0182` | An analyst adds an opportunity to investigate (found while answering the lead) | `PROPOSED` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — `<PiqDiagnosticsPanel />` moves inside `<main class="piq-main">`,
  below `<article class="piq-content">`, so every page still reports into it and the panel reports *beside* the page.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` loses `position`, `right`, `bottom`, `z-index` and
  the viewport width, and gains the reading column's width (`max-width: 78rem`) and a top margin; the bar gains the
  surface-2 background, a hover and a focus ring so the collapsed state reads as a control. The list keeps its bounded
  height and scroll.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsTests.cs`** — **1 new fact**,
  `ThePanelIsPartOfThePageAndNotAFloatingOverlay`: the panel renders inside `main.piq-main`, and the rule carries no
  fixed/absolute positioning, no stacking and no corner offsets.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell route asserts the computed `position` is `static` and that the
  panel is inside `main.piq-main` (`static|in-main`), then clicks the chevron and observes `aria-expanded="true"` with the
  entries or the empty state rendered; the check now holds **24 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.10`.
- **Documentation** — `DEC-133`, the `WAVE-3.12` backlog section with `WI-0181` and the discovered `WI-0182`, this
  record and the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **670 passed / 0 failed** (669 + 1) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged; no route or schema touched) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **6 routes / 24 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **6 routes / 24 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.10`, `sha256:522072b9…`, **158 049 558 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.12`.

## Residual

- **The panel reflows the page when open** — the trade of in-flow placement; an overlay hid content instead.
- **It sits at the end of the content**, so a long page requires a scroll to reach it. A sticky/docked variant would be a
  new decision (`DEC-133`).
- **The screenshot shows the collapsed bar**, because the check captures after asserting the expanded state and
  collapsing it again.
- **`WI-0182` is `PROPOSED`**: there is still no way for an analyst to add an opportunity — the ingestion job only
  enriches opportunities that already have a row, and nothing creates one. It is a write path (API onboarding route), a
  capability and an audit row, and it amends `DEC-090` — a decision, not a tweak.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The seed is `docs/handoff/UI-Session-2-Kickoff.md` (now carrying `WI-0182`); `Programme-Close.md` remains the programme
hand-over.
