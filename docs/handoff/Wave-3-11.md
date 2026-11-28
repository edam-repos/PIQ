# Wave Handoff Record · `WAVE-3.11` — The Client Proves It Paints

**Session**: `Stage-3-Wave-3.11` (single wave) · **Date**: 2026-11-28 · **Status**: `DONE`

## Scope

The client's presentation had been *claimed* in every previous wave and *observed* in none: `DEC-091` refuses a render
claim without evidence, the gate has no browser, and every "the page renders" acceptance criterion rested on a build, a
unit fact or a `200`. The UI seed (`docs/handoff/UI-Session-Kickoff.md`) named that as the one decision that had to be
taken first, because it changes what "done" means for every visual item after it.

The lead opened the session (`DEC-130`) with three items — the render evidence, the two library panels that stay light in
dark mode, and the component-system decision — and chose the **package-free** evidence route (`DEC-131`): a harness over
the browser already installed, not a Playwright dependency the npm registry could not deliver today.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0096` | Prove the client renders, not only that it compiles (amended: the package-free harness) | `DONE` |
| `WI-0170` | The ApexCharts and Plotly panels in dark mode | `DONE` |
| `WI-0114` | Decide the component system, or record the hand-written arm as the standard | `DONE` |
| `WI-0180` | The dashboard's attribution panel was bound to a literal string (discovered here) | `DONE` |

## What changed

- **`tools/Invoke-ClientRenderCheck.ps1`** (new) — the instrument's entry point: reads `.env`, signs in through
  `POST /api/security/development-token`, seeds the `piq-session` record (`DEC-128`), resolves a recorded opportunity,
  finds the installed Chrome (then Edge), runs the driver, prints every assertion as a number, and exits **0**/**1**/**2**
  (2 = no browser, observed with `-BrowserPath 'C:\does\not\exist.exe'`, a named absence, never a pass).
- **`tools/client-render-check/check.mjs`** (new) — a dependency-free DevTools-protocol driver: headless browser with a
  throwaway profile, session seeded on the app's origin, named route assertions (text, count, computed colour, attribute,
  expression), a post-action assertion for the theme toggle, a PNG per route, and the browser's version in its output.
- **`tools/Seed-RenderFixture.ps1`** (new) — the disposable store's render fixture: eight bars, one reconciling
  attribution and six option contracts on `SMOKE-ZZ`, idempotent, labelled not-investment-data (`DEC-118`'s posture).
- **`src/PIQ.Client.Shared/PiqChartPalette.cs`** (new) — the palette the two library charts draw with, its `:root`
  fallback, and `Coalesce` so a blank read cannot become an empty colour.
- **`src/PIQ.Client.Wasm/Services/PiqChartTheme.cs`** (new) — one palette per page, re-read on `piq-theme-changed`,
  raising `Changed`; registered scoped in `Program.cs`.
- **`src/PIQ.Client.Wasm/wwwroot/js/piq-chart-theme.js`** (new) — the seam that reads `--piq-chart-*`, `--piq-surface`,
  `--piq-border` and `--piq-text` and calls back into .NET; it owns no colour and writes no attribute.
- **`src/PIQ.Client.Wasm/Components/PiqReturnAttribution.razor`** (ApexCharts) and **`PiqRiskSurfaces.razor`** (three
  Plotly figures) — options and layouts built from the palette, a subscription, a disposal, and a palette key so a theme
  change recreates the chart (neither library repaints from a changed options object alone).
- **`src/PIQ.Client.Wasm/Pages/Dashboard.razor`** — `AttributionProblem="@attributionProblem"` (`WI-0180`): the panel
  had been bound to a string literal and could never draw.
- **`src/PIQ.Client.Wasm/_Imports.razor`** — the services namespace.
- **`tests/PIQ.UnitTests/Client/PiqChartThemeContractTests.cs`** (new) — **7 facts**: the fallback equals the
  stylesheet, both palettes define every token, blank and partial reads, the module owns no colour, neither component
  carries one and both subscribe/dispose, one registration.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.9`.
- **Documentation** — `DEC-130` (the session), `DEC-131` (the evidence route), `DEC-132` (the component system, and
  `DEC-061`'s question closed), the `WAVE-3.11` backlog section with `WI-0180`, the validation section, and the next
  session's seed (`UI-Session-2-Kickoff.md`).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **669 passed / 0 failed** (662 + 7) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged; no route or schema touched) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **6 routes / 21 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **6 routes / 21 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.9`, `sha256:bb60cde6…`, **158 049 761 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.11`. The PNGs are in `artifacts/render-check/<theme>/`
(git-ignored, regenerated by the two commands above).

## Residual

- **The gate is not hermetic.** It needs an installed browser; a CI host would have to provision Chrome. `DEC-131` records
  the trade rather than hiding it.
- **The screenshots are not committed.** The evidence is the command, the printed numbers and `result.json`; the PNGs are
  regenerable.
- **The render fixture is not data.** It lives on the disposable container's `SMOKE-ZZ`; `down -v` destroys it.
- **A theme change recreates the chart.** Interactive state inside the library figure (zoom, hover) does not survive the
  repaint; the figure is redrawn from the same recorded payload.
- **The dashboard shows one warning on the fixture.** It has no living thesis, so `GET /api/thesis/{id}` answers 404 and
  the diagnostics panel opens with one warning; the render check tolerates that route deliberately.
- **The remaining UI items stay `PROPOSED`** — thesis authoring (`WI-0112`), the catalog read (`WI-0113`), the memory
  narrative (`WI-0115`), the risk surface (`WI-0139`), the bundle-size items (`WI-0101`, `WI-0106`, `WI-0111`), the
  scenario absence (`WI-0104`), the small gaps (`WI-0109`, `WI-0110`, `WI-0088`, `WI-0093`) and the screens for the
  risk-model, analogue and calibration routes. None was absorbed.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The seed for a second UI session is `docs/handoff/UI-Session-2-Kickoff.md`: the remaining items, the now-verified render
gate, the commands, the traps and the first three moves. `Programme-Close.md` remains the programme hand-over.
