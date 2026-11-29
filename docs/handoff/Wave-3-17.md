# Wave Handoff Record · `WAVE-3.17` — The Dock Below the Banner, and Its Title

**Session**: `Stage-3-Wave-3.17` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead accepted the dock's position and asked for three adjustments: keep it at the far right, start it **below the
main banner**, title it **"Diagnostics" only**, and give the button padding so the severity dot does not sit against the
border.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0191` | The dock starts below the banner, is titled Diagnostics, and clears its border | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — the panel moves inside `.piq-workspace`, after the page, so its
  top is the banner's bottom and its right is the window's edge.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor.css`** — the workspace is `position: relative`; the reserved width
  moves from the shell to `.piq-main` (`padding-right: 3rem`, `min(22rem, 40vw)` when open).
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` is `position: absolute; top/right/bottom: 0`;the rail
  is a `3rem` column with `padding: 1.4rem 0.6rem` and a `1.1rem` gap; the open header is a row with `padding: 0.5rem
  0.75rem`, the single-word heading and the actions; the counts are a status line inside the panel.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** — the rail shows the dot, **Diagnostics** and the chevron
  only; the open header is `Diagnostics` (heading), Copy, Clear and Hide; the status line follows.
- **`tests/PIQ.UnitTests/Client/PiqShellSurfacesTests.cs`** — the far-right fact updated to the workspace anchoring, the
  reserved width on `.piq-main`, the single-word label and no rail count.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell asserts `window-right|below-banner|to-bottom|absolute`, the exact
  rail label **Diagnostics**, and that the page ends left of the dock; the status line is asserted after expanding —
  **8 routes / 41 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.15`.
- **Documentation** — `DEC-142` (with `DEC-141` amended), the `WAVE-3.17` backlog section, this record and the validation
  section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 41 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 41 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.15`, `sha256:b4727e86…`, **158 070 289 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.17`.

## Residual

- **The rail reserves 3rem of the workbench width**; open, the page narrows by `min(22rem, 40vw)`.
- **The counts are only visible when the panel is open** — the rail is the single word plus the severity dot.
- **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan; it is the recommended next wave.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
Seed: `docs/handoff/UI-Session-2-Kickoff.md`; recommended next scope: `WI-0182`.
