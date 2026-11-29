# Wave Handoff Record · `WAVE-3.20` — The Diagnostics Trace Level

**Session**: `Stage-3-Wave-3.20` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead asked for a settings option that raises the diagnostics trace level, so an analyst can see the *workflow* of a
request — which call, to which route, how long it took — and not only its failures. This wave makes the level an opted-in
display preference on top of the existing sink: **Failures only** (today's default), **Workflow** and **Verbose**, stored
per browser under `piq-trace`, admitted by the one sink and bounded as before. The API, schema, analytics and the client's
read-only posture are untouched.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0194` | A trace level in Settings: failures, workflow or verbose | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/PiqTraceLevel.cs`** (new) — the three levels, their exact labels and their storage values, with
  `Parse` treating an absent or unknown value as failures.
- **`src/PIQ.Client.Shared/PiqDiagnostics.cs`** — the sink owns `TraceLevel` (`SetTraceLevel`, `Admits`, `Trace`,
  `TraceVerbose`); `Report` returns `null` when the level or the bound does not admit an entry. Information shares the
  200-entry capacity but **never evicts a failure**: an issue displaces the oldest Info first, and an Info entry with no
  Info to displace is dropped. `ErrorCount`/`WarningCount` remain issue-only.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — the one boundary traces exactly one entry per successful call
  (`METHOD /path answered STATUS in N ms`) and carries the elapsed time on the one failure entry; the route is
  `AbsolutePath`, so no query value reaches the panel.
- **`src/PIQ.Client.Wasm/wwwroot/js/piq-trace.js`** (new) — the one owner of the `piq-trace` key (`get`/`set`),
  defaulting a missing or refused value to `failures`.
- **`src/PIQ.Client.Wasm/Services/PiqTraceStorage.cs`**, **`PiqTracePreference.cs`** (new) — the C# side of that module and
  the startup step that applies the level **before the session restore**, so a Verbose restore is admitted at the chosen
  level. `Program.cs` registers the storage and runs the preference first.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — one `LocationChanged` subscription records the location the shell
  opened on and every navigation as Verbose lines; it is released with the shell.
- **`src/PIQ.Client.Wasm/Services/PiqSessionPersistence.cs`**, **`Pages/SignIn.razor`**, **`Shared/PiqTopAppBar.razor`**,
  **`Shared/PiqSettingsDialog.razor`** — the session lifecycle lines (restore outcome, sign-in, sign-out) and the
  **Traceability** section in Settings: the three choices with `aria-pressed`, a sentence naming `piq-trace` and saying it
  is not a credential, and a stated refusal when the browser will not remember the choice.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the trace choice shares the theme choice's selected styling.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsTests.cs`** — **8 new facts** (default gating, Workflow/Verbose, level
  change, failures at every level, eviction order, bounded information) plus the updated existing facts.
- **`tests/PIQ.UnitTests/Client/PiqApiClientTests.cs`** — **4 new facts** (one Info per successful call, none at the
  default, the failure's elapsed time, path-only routes on both sides).
- **`tests/PIQ.UnitTests/Client/PiqTraceContractTests.cs`** (new) — **6 facts** pinning the key/module, the read-before-
  restore order, the Settings section, the one boundary, the Verbose-only lifecycle lines and the styling.
- **`tools/Invoke-ClientRenderCheck.ps1`** + **`tools/client-render-check/check.mjs`** — the render check gains a
  `route.storage` hook (a route can be loaded with a stored level) and three routes: `settings-trace` (choosing Workflow
  writes `piq-trace`), `trace` (a fresh Workflow load records its calls, with no issue and no navigation line) and
  `trace-verbose` (a fresh Verbose load adds the navigation and session lines). **8 routes / 47 assertions** became
  **11 routes / 69 assertions** per theme.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.19`; the build script's default tag
  was stale (`3.3.6`) and now matches the compose file.
- **Documentation** — `DEC-145` accepted with its five open points settled, the `WAVE-3.20` backlog section with its
  master-table row, this record and the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **713 passed / 0 failed** (695 + 18) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **158 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **11 routes / 69 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.19`, `sha256:715d9115…`, **158 092 061 B**, **350 files** |

**Render evidence, in the recorded output:** the Workflow load shows `GET /api/opportunities answered 200 in 36 ms` and
`GET /api/security/me answered 200 in 24 ms`, status **no issues**, dot **is-quiet**, and **0** navigation lines; the
Verbose load adds `Navigation Opened /` and `Session Restored the stored session for Development Analyst.`; the default
modal shows **Failures only | Workflow | Verbose** with the first selected, and choosing Workflow stores
`piq-trace = workflow`.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.20`.

## Residual

- **Information is bounded, not guaranteed.** It is the first eviction candidate and is dropped rather than evicting a
  failure; a sink already holding 200 failures records no workflow lines (`DEC-145` point 5). If that proves wrong in
  use, a reserved slice is its own decision.
- **Workflow traces successful calls only**; a refusal keeps its one entry, now with its elapsed time.
- **The route is the path only** — a query value never reaches the panel, including in the failure detail, which is a
  narrowing of the previous `PathAndQuery` (`DEC-145` point 4).
- **The level is per browser and per origin**, not per principal; there is no server-side telemetry.
- **No new package, route, migration or schema.**

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
`WI-0112` (the thesis write path) remains the recommended next scope; `WI-0158` (the cloud arm) is the alternative track.
