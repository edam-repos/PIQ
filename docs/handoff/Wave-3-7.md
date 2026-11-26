# Wave Handoff Record · `WAVE-3.7` — Light Theme by Default

**Session**: `Stage-3-Wave-3.7` (single wave) · **Date**: 2026-11-26 · **Status**: `DONE`

## Scope

The client shipped one palette — the dark one — as `:root` variables plus a handful of colours inside the two JavaScript
chart modules. The human lead asked for a **light theme in addition**, with **light as the default**; `DEC-127` records
the direction and the shape chosen: the palette becomes a contract of tokens with two values, the document picks one,
and a toggle remembers the choice.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0171` | The light palette, the dark palette and the default | `DONE` |
| `WI-0172` | The chart engines follow the theme | `DONE` |

## What changed

- **`wwwroot/css/app.css`** — `:root` is now the **light** palette (28 colour tokens, `color-scheme: light`), and
  `html[data-theme="dark"]` repeats the same tokens with the palette the platform shipped. The literals the stylesheet
  still carried (code chrome, hover tints, shadows, the error banner, on-accent text) became tokens, so no rule keeps a
  colour from one theme.
- **`wwwroot/index.html`** — `<html data-theme="light">`, a light `theme-color`, and a small inline script that applies a
  stored `dark` choice **before the stylesheet paints**, so a reload does not flash.
- **`wwwroot/js/piq-theme.js`** (new) — owns `data-theme`, the `piq-theme` storage key and the `piq-theme-changed`
  event; `get`, `set`, `toggle`.
- **`Shared/PiqTopAppBar.razor`** — the toggle, labelled with the theme it switches *to*.
- **`wwwroot/js/piq-price-chart.js`** — reads `--piq-chart-*`, `--piq-healthy`, `--piq-critical` at render; repaints the
  chart, candles, line and volume bars on the event; disposal removes the listener.
- **`wwwroot/js/piq-mermaid.js`** — `diagramTheme()` from the document attribute, `configure()` extracted,
  `repaint(state)` re-renders each diagram from its stored source and keeps the zoom.
- **`tests/PIQ.UnitTests/Client/PiqThemeContractTests.cs`** (new) — **5 facts**: the light default and its pre-paint
  ordering, the equal colour-token sets, no self-referential token, one owner of the attribute and its event, and both
  engines reading the palette instead of carrying one.
- **`tools/Invoke-HostedSmokeTest.ps1`** — the shell claim reports `light-default`, and the theme module is a claim of
  its own (**11 claims**).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **648 passed / 0 failed** (643 + 5) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **11 claims held** — `light-default=True`, theme module **200** |
| Container probes | `/` **200** with `data-theme="light"`; `/js/piq-theme.js` **200** `text/javascript`; `/css/app.css` holds the light background and the dark block with its literal tints |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.7`.

## Residual

- **The render is not proved** (`DEC-091`, `WI-0096`): what is proved is the document default, the palette contract, the
  event wiring and the served files.
- **`WI-0170`** (`PROPOSED`) — ApexCharts and Plotly keep their library palettes: light-friendly by default and unchanged
  in dark mode, exactly as before this wave.
- **The OS preference is deliberately ignored**; `DEC-127` records it so a later session does not "fix" it silently.
- **The image tag did not move** (`piq/webapi:3.3.6`) — the artefact was rebuilt and its new id recorded; the tag line is
  the deliverable's, the id is the build's.

## Next

No wave is defined ahead. The next session still needs a Level-1 decision (`DEC-126` §5); the programme's deferral
register is unchanged by a presentation change.
