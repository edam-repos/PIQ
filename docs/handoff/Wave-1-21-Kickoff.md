# WAVE-1.21 Kickoff · Hardening & Cost Closure

**Session**: `Session: Stage-1-Wave-1.21` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.21` · **Items**: `WI-0100`, `WI-0105`, `WI-0098` · **Entry item**: `WI-0100` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-18.md` (`WAVE-1.18` closed 2026-11-26: `WI-0037` and `WI-0038` `DONE`, five decisions
recorded, four discoveries logged).
**Why this wave is next**: `DEC-073`. `WAVE-1.18`'s planning showed Mermaid's honest scope is a status-grouped graph and a
one-hop flow, while a live defect and a measured cost are open. Hardening runs now; `WAVE-1.22` (`WI-0102`, the recorded
moving-average line) follows; Mermaid's `WAVE-1.19` follows that.
**Baseline handed over (2026-11-26, verified)**: Release **0 warnings / 0 errors** · unit **429 passed / 0 failed** ·
integration **119 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 7 migrations** (this wave adds
none) · client publish **381 files / 37.52 MB**, of which **10 primary chart files / 7.27 MB** · secret scan **0 hits** ·
SDK **11.0.100** (10.0.404 also installed, no `global.json`).

**Read this first, then declare the session and set `WI-0100` `READY`.** This brief is the whole seed.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/backlog/backlog-index.md` § *Wave 1.21* and the three items (`WI-0100`, `WI-0105`, `WI-0098`), then § *Wave 1.18*
   and § *Wave 1.22* (what follows).
3. `docs/handoff/Wave-1-18.md`, `docs/validation/validation-index.md` § `WAVE-1.18`, and `DEC-071`, `DEC-073`.
4. The code the three items touch: `src/PIQ.Client.Shared/PiqSessionState.cs`, `src/PIQ.Client.Wasm/Pages/OpportunityDetail.razor`,
   `Pages/Dashboard.razor`, `Shared/PiqNavDrawer.razor`, `tests/PIQ.UnitTests/Client/PiqSessionStateTests.cs`,
   `src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj`, and `tools/Run-PiqTests.ps1`.

Declare the session in your first answer: `Session: Stage-1-Wave-1.21` · wave range `WAVE-1.21` · item range `WI-0100`,
`WI-0105`, `WI-0098` · next item `WI-0100`.

## 2. Scope

| WI | Content | What "done" means |
| :--- | :--- | :--- |
| `WI-0100` (P2) | `PiqSessionState.SelectOpportunity` publishes on **every** call, changed or not. `Pages/OpportunityDetail.razor` selects the opportunity it just loaded while subscribed to `Changed`, so each successful load schedules another: an unbounded read sequence while the page is open | One event per **real** change (identifier **and** symbol), none for a repeat; pages that select what they loaded are audited; unit facts pin both |
| `WI-0105` (P3) | The chart packages publish everything they ship: `plotly-3.7.0.min.js` 4 851 164 B **and** `plotly-basic-3.7.0.min.js` 1 119 926 B (one is loaded), `apexcharts.full.min.js` 1 362 629 B plus 62 locale files and an unused `ignite-ui` script, the vendored `lightweight-charts` 198 600 B — **10 primary files / 7.27 MB** | Either the publish is trimmed, or a recorded decision states why the whole distribution ships; size re-measured and the secret scan still clean |
| `WI-0098` (P3) | No `global.json`; `dotnet build` resolves 11.0.100 on this machine while older wave records were taken on 10.0.404 — the "zero-warning" gate runs on whichever SDK is installed | `global.json` pins the band the solution is validated on; `dotnet --version` from the repository root reports it; the gate is re-run and recorded once against the pin |

**Right-sizing note**: `WI-0105` may legitimately end as a **recorded accepted cost** rather than a code change — static web
assets arrive from a package's own props and are not trivially excluded. That is a valid outcome for the item; what is not
valid is leaving the 7.27 MB unmentioned.

## 3. Day-one decisions, before the first edit

1. **Where the loop is fixed.** `WI-0100` can be closed in the container (publish only when the selection changes) or in the
   pages (never select what you just loaded). The item's acceptance criterion is the container's behaviour, and the pages
   still need an audit either way — decide whether the fix is container-only plus an audit list, or container plus page
   changes, and say which pages change.
2. **What "the same selection" means.** Identifier and symbol both, or identifier only? A symbol can change while the
   identifier does not; a repeat that redraws the shell for a renamed ticker is a real change, so the comparison is likely
   `(OpportunityId, Symbol)` — decide it in writing.
3. **Disposal interplay.** `PiqSessionState` forgets its credentials and stops publishing after `Dispose` (`WI-0045`); the fix
   must not make a disposed container publish, and the existing `PiqSessionStateTests` facts must keep passing unchanged.
4. **The bundle question.** Trim or accept? If trimming: which artefacts (the unused `plotly` build, the 62 locales, the
   `ignite-ui` feature script), and does trimming mean excluding static web assets from the publish or dropping a wrapper in
   favour of a vendored build (`DEC-069` is the precedent for the second). If accepting: measure, record, and give the number
   a home in the validation record.
5. **The SDK pin.** Pin the **11.0.100** band, because every gate since `WAVE-1.6` — including this wave's baseline — was
   measured on it, and pinning 10.0.404 would silently change the compiler and analyzer set the "zero warnings" claim refers
   to. If a rollback to 10.x is wanted, that is a bigger decision than this item and should say so.

## 4. What already exists

- **`PiqSessionState`** (`src/PIQ.Client.Shared`): package-free, `IDisposable`, holds the credentials, the selected
  opportunity and one `Changed` event; `PiqMainLayout` cascades it once, the pages consume it as a `[CascadingParameter]`, and
  a disposed container forgets its token and stops publishing. `PiqSessionStateTests` (4 facts) already pin "one event per
  selection", "sign-out clears both", "a disposed container publishes nothing" and "a credential change reaches the
  container" — the new facts belong in that file.
- **The pages that select.** `Pages/OpportunityDetail.razor` selects what it loaded while subscribed (the defect).
  `Pages/Dashboard.razor` selects only when the analyst opens the agent drawer (correct). `Shared/PiqBreadcrumbs.razor` and
  `PiqNavDrawer.razor` read the selection without selecting. The audit must cover every `SelectOpportunity` caller.
- **The publish path.** The client publishes via `dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o
  <dir>`; the chart assets live under `_content/Blazor-ApexCharts/…` and `_content/Plotly.Blazor/…` (package static web
  assets) and `wwwroot/js/vendor/` (committed). Measure with a file count plus a size total, as `WAVE-1.18` did.
- **The gate.** `tools/Run-PiqTests.ps1` runs the **built** Debug output and prints the build timestamp; `Verify-SessionSeam.ps1`
  is the six-check seam plus `.env` tracking. Both are the evidence mechanism for this wave.

## 5. Design constraints that bind this wave

1. **A defect fix is behaviour, not cosmetics.** The container's `Changed` event is how the shell, the breadcrumbs and the
   drawer stay in step (`WI-0045`); silencing it wholesale would fix the loop by breaking the state.
2. **No package, no migration, no new route.** This wave is closure; if an item appears to need a package, log it instead.
3. **Every recorded number keeps its home.** The bundle measurements, the SDK version and the defect's before/after belong in
   the validation record and the backlog evidence, not in a chat message.
4. **The client still holds no secret**, and nothing in the publish trimming may drop `appsettings.json` or the SPA fallback.
5. **Closed waves are not re-opened.** `WAVE-1.18`'s components are touched only where `WI-0100` actually reaches
   (`OpportunityDetail.razor` is not one of them; the container is).
6. **Do not add bUnit** (`WI-0096` is still `PROPOSED`) and **do not renumber waves** — `DEC-073` records delivery order, and
   wave numbers are labels.

## 6. Configuration & secrets

Nothing secret. `wwwroot/appsettings.json` keeps `PiqApi:BaseAddress` as its only key; `global.json` is a repository file, not
configuration. The publish folder is build output — never committed.

## 7. Environment & verified commands

```powershell
dotnet --list-sdks                                 # 10.0.404 and 11.0.100 installed → 2026-11-26
dotnet build PIQ.slnx -c Release                   # 0 warnings, 0 errors

# The build gate needs named pipes; a confined sandbox fails as MSB3883 with "0 errors".
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 429 passed / 0 failed at the wave's open
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 119 passed / 0 failed at the wave's open

# Bundle measurement (the same shape WAVE-1.18 used)
dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o <temp>\piqclient
Get-ChildItem <temp>\piqclient\wwwroot -Recurse -File | Measure-Object Length -Sum

pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

The compose group must be up for the integration suite: `piq-postgres` (5432), `piq-catalog-mssql` (1434); the system of record
is the host SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from `.env` plus a local identity.

## 8. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`** — or, in the sandbox, `MSBuild server unavailable` then `Build FAILED … 0 Error(s)`
   with no project output. Run the gate where the compiler server can open a pipe.
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`) — use `tools/Run-PiqTests.ps1` (`DEC-050`), build
   **Debug** first, and read the printed build timestamp.
3. **A running dev server locks the client's output folder** — stop it before `dotnet build`/`dotnet publish`.
4. **`global.json` is honoured before the SDK resolves the project** — a bad `rollForward` value fails every command with a
   message that looks like a missing SDK. Pin the band, run `dotnet --version` from the repository root, and re-run the gate.
5. **Trimming package static web assets is not a `<Content Remove>`** — they arrive from the package's `build/*.props` as
   `StaticWebAsset` items. If the trim fights the package, record the cost (`DEC-069`'s vendoring is the alternative route).
6. **`PiqSessionState` is consumed as a `[CascadingParameter]`** on pages and injected in the shell — a second copy would keep
   its own selection. Fix the one container.
7. **Razor nullability**: bind through `else if (item is { } value)`, and capture a nullable parameter into a local before a
   lambda.
8. **A published-file count is not comparable across waves** unless the method matches: `WAVE-1.18` counted all files
   including `.br`/`.gz` (381) while `WAVE-1.17` counted 428 the same way; state the method beside the number.
9. **Do not "fix" the loop by removing `Changed`** — the shell, breadcrumbs and drawer all read the selection through it.
10. **The seam script's four mechanical checks** are cheap to run and easy to break: a new wave section needs a master-table
    row, a `DONE` wave needs its closure record or a validation section, and `current-handoff.md` must name the newest history
    row's session.

## 9. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per work
item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.21`, `current-handoff.md` +
`handoff-history.md` updated, a kickoff brief for `WAVE-1.22`, and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.
Wave-specific: the defect is proven fixed by a unit fact (one event per real change, none for a repeat) **and** by the absence
of a self-retriggering load on the audited page; the bundle is trimmed or its cost recorded with a measured number; the SDK pin
is in `global.json` and the gate re-run against it; the secret scan stays clean.

## 10. First three moves

1. Declare the session, set `WI-0100` `READY`, take the five decisions in §3 **in writing** (`DEC-074` onward) before the first
   edit — starting with what "the same selection" means, because it defines the fix.
2. Close `WI-0100`: publish only on a real change, audit every `SelectOpportunity` caller, and add the unit facts to
   `PiqSessionStateTests`; then prove the page no longer reloads itself.
3. Then the two small items — measure the publish and decide trim-or-accept (`WI-0105`), pin **11.0.100** and re-run the gate
   (`WI-0098`) — and close the wave with the seed for `WAVE-1.22` (`WI-0102`, the recorded moving-average line).
