# Wave Handoff Record · `WAVE-3.14` — Finding the Diagnostics Panel, and One Theme Control

**Session**: `Stage-3-Wave-3.14` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead could not find the diagnostics panel: *"I don't have access to the diagnostics dockable and expandable panel!
where it is?"* The panel was there and correct — measured flush with the bottom edge of the main panel, full width,
hit-testable — but a 38-pixel strip at the extreme bottom of the window reads as a status line, and nothing else in the
shell pointed at it. The same message retired the top bar's "Dark theme" button: the Settings modal now owns the theme.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0185` | The diagnostics panel is reachable from the drawer, and says how to open it | `DONE` |
| `WI-0186` | The theme control lives only in Settings | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Services/PiqDiagnosticsView.cs`** (new) — one scoped state for "is the docked panel open", with
  `Expand`/`Collapse`/`Toggle` publishing only on a real change.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** — reads `View.IsExpanded` instead of its private field,
  subscribes to `View.Changed`, and its bar now reads **Show** / **Hide** beside the chevron.
- **`src/PIQ.Client.Wasm/Shared/PiqNavDrawer.razor`** — a **Diagnostics** action immediately above Settings, with a count
  badge while there are issues, expanding the panel through the view; the drawer is now `IDisposable` because it
  subscribes to the sink's `Changed`.
- **`src/PIQ.Client.Wasm/Shared/PiqTopAppBar.razor`** — the theme button, its module import, its theme field and its
  `PiqChartTheme` subscription are removed; the bar keeps navigation, brand, session, Sign in/out and the agent drawer.
- **`src/PIQ.Client.Wasm/Program.cs`** — `AddScoped<PiqDiagnosticsView>()`.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the nav action is a flex row (icon, label, badge), `.piq-nav-badge`
  with warning/error tones, `.piq-nav-diagnostics` takes the `margin-top: auto` that pins the bottom group, and
  `.piq-diagnostics-action` is the Show/Hide label.
- **`tests/PIQ.UnitTests/Client/`** — **2 new facts** (`PiqShellSurfacesTests.TheDiagnosticsPanelIsReachableFromTheDrawerAndSharesOneState`,
  `TheTopBarNoLongerCarriesAThemeControl`) and the collapsible-panel fact updated to the shared state.
- **`tools/Invoke-ClientRenderCheck.ps1`** — a `diagnostics` route opens the panel from the drawer and asserts the
  entry, the expansion and the **Hide** label; the shell route asserts the top bar carries no theme text — **8 routes /
  37 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.12`.
- **Documentation** — `DEC-136`, `DEC-137`, `DEC-127`'s status amended, the `WAVE-3.14` backlog section, this record and
  the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **674 passed / 0 failed** (672 + 2) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 37 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 37 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.12`, `sha256:7c227767…`, **158 063 829 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.14`.

## Residual

- **The panel is still docked at the bottom edge** — this wave makes it findable and labelled, not relocated.
- **The drawer's count badge is a live subscription**, so the drawer is now disposable; it lives as long as the page.
- **No keyboard shortcut or top-bar status chip** for diagnostics; either would be a new decision.
- **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan; it is the recommended next wave.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The seed is `docs/handoff/UI-Session-2-Kickoff.md`; the recommended next scope is `WI-0182` (add a stock symbol to
track) with `WI-0112` (thesis authoring) as the alternative.
