# Wave 3.20 — Kickoff brief

*Seed document for a **new session**: `Session: Stage-3-Wave-3.20` (proposed name — the session chooses its own with its own decision)*
*Prepared 2026-11-29, after `WAVE-3.19` closed · entry work item `WI-0194` (last allocated: `WI-0194`) · **not an authorization***

This is a seed, not a permission. Every session in this repository opens on a **Level-1 decision recorded as a `DEC-`**
(`DEC-130`, `DEC-133`, `DEC-136`, `DEC-138`, `DEC-141`, `DEC-143`, `DEC-144`): the human lead names the scope, and the
session writes its wave section **with** its master-table row before the first edit (`AGENTS.md` §7). `WI-0194` is
`PROPOSED`; `DEC-145` is **drafted**, not accepted.

## 1. Where the platform stands today (verified 2026-11-29)

| Fact | Value |
| :--- | :--- |
| Build / suites | Release **0 warnings / 0 errors** · unit **695 passed** · integration **158 passed** |
| Render evidence | `pwsh -File tools/Invoke-ClientRenderCheck.ps1` → **8 routes / 47 assertions**, exit 0 · `-Theme dark` → the same |
| Deployment check | `pwsh -File tools/Invoke-HostedSmokeTest.ps1` → **14 claims**, exit 0 |
| Image | `piq/webapi:3.3.18` — API + the WASM client under `wwwroot` (**347 files**) |
| The app | <http://localhost:5100> — the API serves the client from the same origin (`DEC-124`) |
| The client now writes once | **Track a new opportunity** (`POST /api/opportunities`, `DEC-144`); every other route is a read |
| Diagnostics | a sink (`PiqDiagnostics`, 200 entries) + a docked panel at the far right, below the banner (`DEC-129`, `DEC-143`) |
| Settings | the drawer's last entry opens a modal: Appearance (theme), Session, About (`DEC-135`, `DEC-136`) |

**What the last sessions settled, and got** (do not re-litigate): the render gate (`DEC-131`), the dock's position and
layout (`DEC-137`…`DEC-143`), the user menu (`DEC-139`), the one client write and symbol onboarding (`DEC-144`).

## 2. What already exists — the trace level must use it, not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| The sink | `src/PIQ.Client.Shared/PiqDiagnostics.cs` — bounded at 200, newest first, severity/source/message/detail, `Changed`, error/warning counters | `PiqDiagnosticsTests` (7 facts) |
| The client's one API boundary | `src/PIQ.Client.Shared/PiqApiClient.cs` — `SendAsync` is where every call passes and where failures are already reported (`DEC-129`) | `PiqApiClientTests`, `PiqDiagnosticsTests` |
| The panel | `src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor` + `Services/PiqDiagnosticsView.cs` (one shared open state) | `PiqShellSurfacesTests` (2 facts) |
| The settings modal | `src/PIQ.Client.Wasm/Shared/PiqSettingsDialog.razor` — Appearance / Session / About, Escape/backdrop/Close, no storage of its own | `PiqShellSurfacesTests` |
| The stored-preference pattern | `wwwroot/js/piq-theme.js` (`piq-theme`) and `wwwroot/js/piq-session.js` (`piq-session`) — one module, one key, failures treated as "not set" | `PiqThemeContractTests`, `PiqSessionContractTests` |
| The render check | `tools/Invoke-ClientRenderCheck.ps1` + `tools/client-render-check/check.mjs` — 8 routes, DOM assertions, PNGs | `DEC-131`; numbers in the validation index |

## 3. Decisions in force that bind this work

| Decision | What it forbids or requires |
| :--- | :--- |
| `DEC-061` **closed by `DEC-132`** | The client is package-free; hand-written components are the standard |
| `DEC-129` | Failures go to the one sink; the panel stays collapsed until something is worth attention |
| `DEC-135`, `DEC-136` | Settings live in the drawer's modal; it is the **only** theme control |
| `DEC-137`, `DEC-143` | The panel is an in-flow column of the workbench at the far right, below the banner; it cannot cover the page |
| `DEC-062`, `DEC-128` | No secret in the bundle or in a committed file; the only browser keys today are `piq-theme` and `piq-session` |
| `DEC-145` (draft) | The proposed trace level: Failures / Workflow / Verbose, stored under **`piq-trace`** |

## 4. The item to deliver: `WI-0194` — a trace level in Settings

* *Description*: a **Trace level** in the settings modal — **Failures only** (today's default), **Workflow** (one entry
  per API call: method, route, status, elapsed milliseconds) and **Verbose** (Workflow plus navigation and session
  lifecycle lines) — admitted by the sink, bounded as it is today, stored per browser under `piq-trace`.
* *Acceptance criteria*: the default is Failures only and behaves exactly as today; choosing Workflow records successful
  calls as **info** entries that the panel shows **without** counting them as issues; Verbose adds navigation lines; the
  choice survives a reload; failures are always recorded at every level; the sink keeps its 200-entry bound; the only new
  stored preference is `piq-trace`; no package.

The design detail that matters: **the panel's counts measure issues, not volume.** Info entries must not open the panel
(the auto-expand rule listens to the issue count, `DEC-129`) and must not turn the severity dot red.

## 5. The decision to take on day one

Record **`DEC-145`** as accepted (or amend it) **before the first edit**, naming:

1. the three levels and their exact labels (Failures only · Workflow · Verbose);
2. the new storage key **`piq-trace`** and that it is a display preference, not a credential;
3. **what is traced**: the API boundary (method, path without query values? or full path, status, elapsed ms), navigation
   (`LocationChanged`), and whether the session restore is traced;
4. **what is never traced**: tokens, credentials, payload bodies, query values that could carry an identifier;
5. the retention: the existing 200-entry bound, newest first, and whether Info entries share it with failures (they must).

## 6. Environment and verified commands

```powershell
docker compose up -d                                   # development group (postgres, catalog, rabbitmq)
pwsh -File tools/Start-HostedGroup.ps1                 # dev group + image + store + migrations + 14 claims
# the app: http://localhost:5100   (hard-refresh after every client build)

dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 695 / 0
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 158 / 0 (needs the development group)
pwsh -File tools/Invoke-HostedSmokeTest.ps1            # 14 claims
pwsh -File tools/Seed-RenderFixture.ps1                # once per disposable store; SMOKE-ZZ's bars/attribution/contracts
pwsh -File tools/Invoke-ClientRenderCheck.ps1          # 8 routes / 47 assertions (light)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark
pwsh -File tools/Verify-SessionSeam.ps1                # 7 checks, exit 0
```

Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) and a development identity
(`analyst`, `pm`, `admin` — their `PIQ_DEV_*_PASSWORD` values).

## 7. Traps that have already bitten

1. **The panel's auto-expand is issue-driven** (`DEC-129`): a Workflow entry must not open it or the default becomes a
   firehose. Trace info entries must not reach `ErrorCount`/`WarningCount`.
2. **The sink is bounded at 200** and newest-first: a chatty Workflow page will evict failures. Decide whether failures
   get a reserved slice (the draft says they share the bound; if that is wrong, say so in the decision).
3. **A new `localStorage` key is a decision** (this repository has two: `piq-theme`, `piq-session`); `piq-trace` must be
   added deliberately, read before the first trace, and written through one module — no scattered calls.
4. **`PiqApiClient.SendAsync` is the only boundary**: trace there once, not in every read method.
5. **The image is built in two steps** (`tools/Build-PiqImage.ps1` — publish both projects, stage the client, rewrite the
   API address, then build); a bare `docker build` is not supported.
6. **The render check needs its fixture** (`Seed-RenderFixture.ps1`) and pins `SMOKE-ZZ`; the hosted group's scheduling is
   disabled, so nothing refreshes the fixture on its own.
7. **Fingerprinted assets**: every client build renames `_framework/*`; hard-refresh, a missing file is a 404.
8. **The Event Log provider aborts a local host**; filter it for `dotnet run` (`current-handoff.md` §2).

## 8. Definition of Done for this wave

`AGENTS.md` §9 and §7's seam list, plus: the trace level is recorded as a `DEC-`; the default is unchanged; a Workflow
route shows successful calls **without** any issue count or auto-expand; a Verbose route adds navigation lines; the
choice survives a reload; the render check asserts the **Settings → Traceability** section and a Workflow run's info entry;
unit facts pin the level filtering, the bound and the issue counters; no package; `Verify-SessionSeam` exits 0.

## 9. First three moves

1. **Record the session and its scope** (`DEC-145` accepted, wave section with its master-table row) — before the first
   edit.
2. **Add the level to the sink and the boundary first** — a pure model change with unit facts — then the storage module
   and the Settings section, then the navigation lines.
3. **Prove it with the render check**: open Settings, choose Workflow, navigate, and assert the info entries exist beside
   a still-quiet panel.
