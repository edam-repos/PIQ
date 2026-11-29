# UI Session 2 — Kickoff brief

> **Superseded as the immediate seed (2026-11-29):** the next session is WAVE-3.20 on WI-0194; its seed is
> docs/handoff/Wave-3-20-Kickoff.md. This document remains the broader UI-track seed for the items it lists.

*Seed document for a **new session**: `Session: Stage-3-Wave-3.12` (proposed name — the session chooses its own with its own decision)*
*Prepared 2026-11-28, after `WAVE-3.11` closed · entry work item `WI-0181` (last allocated: `WI-0180`) · **not an authorization***

This is a seed, not a permission. Every session in this repository opens on a **Level-1 decision recorded as a `DEC-`**
(`DEC-110`, `DEC-117`, `DEC-123`, `DEC-126`, `DEC-127`, `DEC-128`, `DEC-129`, `DEC-130`): the human lead names the scope,
and the session writes its wave section **with** its master-table row before the first edit (`AGENTS.md` §7). The
proposed name above is a proposal; nothing is scheduled.

## 1. Where the client stands today (verified 2026-11-28)

| Fact | Value |
| :--- | :--- |
| Build / suites | Release **0 warnings / 0 errors** · unit **695 passed** · integration **158 passed** |
| Render evidence | `pwsh -File tools/Invoke-ClientRenderCheck.ps1` → **8 routes / 37 assertions**, exit 0 · `-Theme dark` → the same, exit 0 |
| Deployment check | `pwsh -File tools/Invoke-HostedSmokeTest.ps1` → **14 claims**, exit 0 |
| Image | `piq/webapi:3.3.18` — API + the WASM client under `wwwroot` (**347 files**) |
| The app | <http://localhost:5100> — the API serves the client from the same origin (`DEC-124`) |
| Theme | light is the default, dark one toggle away; **both chart libraries follow it** (`WI-0170`) |
| Session | 30-day development token, one `piq-session` record restored before first paint (`DEC-128`) |
| Diagnostics | one bounded sink + a panel **in the workbench layout** at the far right, below the banner, always present as a rail titled Diagnostics and unable to cover the page (`DEC-129`, `DEC-143`) |
| Settings | the drawer's last entry, opening a modal with Appearance/Session/About; the only theme control (`DEC-135`, `DEC-136`) |

**What the last session settled, and got** (do not re-litigate): the render gate (`DEC-131`), the two library panels
(`WI-0170`), the component system (`DEC-132`), and the dashboard's dead attribution panel (`WI-0180`).

## 2. What already exists — do not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| Render instrument | `tools/Invoke-ClientRenderCheck.ps1`, `tools/client-render-check/check.mjs` | `DEC-131`; its numbers are in the validation index |
| Render fixture | `tools/Seed-RenderFixture.ps1` (`SMOKE-ZZ`: bars, one attribution, six contracts) | `DEC-118`'s fixture posture |
| Shell and layout | `src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor` | — |
| Top banner (user menu, agent drawer) | `Shared/PiqTopAppBar.razor` | `PiqSessionContractTests`, `PiqDisplayNameTests`; no theme control since `DEC-136`; one-word account since `DEC-139` |
| Menu | `Shared/PiqNavDrawer.razor` | `PiqSessionContractTests` |
| Diagnostics panel | `Components/PiqDiagnosticsPanel.razor`, `wwwroot/js/piq-diagnostics.js` | `PiqDiagnosticsTests` (6 facts) |
| Theme + chart palette | `wwwroot/css/app.css`, `wwwroot/js/piq-theme.js`, `wwwroot/js/piq-chart-theme.js`, `Services/PiqChartTheme.cs`, `PIQ.Client.Shared/PiqChartPalette.cs` | `PiqThemeContractTests` (5), `PiqChartThemeContractTests` (7) |
| Charts | `PiqPriceChart` (TradingView), `PiqDimensionRadar` (SVG), `PiqReturnAttribution` (ApexCharts), `PiqRiskSurfaces` (Plotly), `PiqMermaidDiagram` | `PiqChartInteropContractTests`, `PiqMermaidInteropContractTests` |
| Pages | `Dashboard`, `Opportunities`, `OpportunityDetail`, `RiskSurfaces`, `ThesisMap`, `SignIn`, `NotFound`, four workbenches, `CategoryBComponents` | — |

## 3. Decisions in force that bind UI work

| Decision | What it forbids or requires |
| :--- | :--- |
| `DEC-061` **closed by `DEC-132`** | The client is **package-free and read-only**; hand-written components are the standard; no component library, no bUnit |
| `DEC-083`, `DEC-069` | **No CDN** and no third-party origin: every asset ships in `wwwroot` |
| `DEC-035` | The client **computes no number**: every figure is served |
| `DEC-091` **amended by `DEC-131`** | No render claim without evidence; "it paints" now means a rendered route, an assertion and a PNG |
| `DEC-108` | A new screen is its own decision, including its composition and its absence states |
| `DEC-127` | Light is the default; a colour must be a token defined in **both** palettes |
| `DEC-128` | The session record and its 30-day lifetime are development-only; production is the Entra flow (`WI-0097`) |
| `DEC-129` | Failures go to the one sink; the panel stays collapsed until something is wrong |
| `DEC-131` | The render gate: `tools/Invoke-ClientRenderCheck.ps1`, package-free, a missing browser is a named absence |
| `DEC-062` | No secret in the bundle, no token in a committed file |

## 4. Open UI items (all `PROPOSED` in the backlog)

| Item | Title | Why it matters |
| :--- | :--- | :--- |
| `WI-0182` | **An analyst adds an opportunity to investigate** | There is no route and no screen for it, and ingestion only enriches existing opportunities, so this is the write path an analyst asks for first |
| `WI-0112` | A thesis-authoring write path | The client is read-only; authoring is its own decision (the largest scope here) |
| `WI-0114`-adjacent screens | Risk-model, analogue and calibration surfaces | `DEC-108`: a surface is a decision, and these have no screen |
| `WI-0139` | A risk workbench surface over the cohort reads | Composition of closed reads, not arithmetic |
| `WI-0113` | A catalog read for the browser client | The catalogue viewer has nothing to bind |
| `WI-0115` | Serve the memory record's narrative | Recorded and indexed, never read back |
| `WI-0170` | *(done)* | The next session starts after it |
| `WI-0101`, `WI-0106`, `WI-0111` | Bundle and asset sizes (`PIQ.Domain` assembly, Plotly 5.08 MB, Mermaid 5.28 MB) | Every analyst downloads them |
| `WI-0104` | Simulate a scenario distribution, **or record that the platform does not** | An absence, not a feature |
| `WI-0109`, `WI-0110`, `WI-0088`, `WI-0093` | Small honest gaps: assumption dependency, event-to-expectation link, event identity, stable paging | Each is a sentence or a schema change |

## 5. The first decision the next session must take

Which of the above is the session's scope, and whether it creates a new screen (`DEC-108`) or changes the client's
write path (`WI-0112`). The recommendation, if the lead wants the largest honest gains first: **`WI-0112`** (the client
cannot author a thesis, which is the platform's central act) or a **statistical surface** for the routes that have none
(`WI-0139`, and the risk-model/analogue/calibration screens) — each as its own decision with its composition and its
absence states named.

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
pwsh -File tools/Seed-RenderFixture.ps1                # once per disposable store; bars/attribution/contracts
pwsh -File tools/Invoke-ClientRenderCheck.ps1          # 8 routes / 37 assertions (light)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark
pwsh -File tools/Verify-SessionSeam.ps1                # 7 checks, exit 0
```

Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) and one development identity
(`analyst`, `pm`, `admin` — their `PIQ_DEV_*_PASSWORD` values). The session then survives a refresh for 30 days.

## 7. Traps that have already bitten

1. **Fingerprinted assets.** Every client build renames `_framework/*`; hard-refresh. A missing file is a **404**, not a 401.
2. **Unknown extensions are served** (`BundleContentTypeProvider`): the ICU `.dat` is why the client used to fail to boot.
3. **Static files run before routing**: moving `UsePiqClientBundle()` after `UseRouting` silently stops it serving.
4. **The banner is a subscription**, not a snapshot (`WAVE-3.9`).
5. **The panel attaches after the first render** (`DEC-129`): a pre-shell error is not captured.
6. **A library chart does not repaint from changed options** (`WI-0170`): ApexCharts and Plotly are recreated through a
   palette key, and the key must describe the chart that is **actually drawn** (a dark-first page whose key stayed
   `light` did not repaint).
7. **The render check ignores two noisy 404s** — `/favicon.ico` and the dev server's `/dotnet-browser-tools/` — because
   neither is a fact about the page. Any other network error fails the route.
8. **The seeded theme is applied before the first navigation**; the check's first navigation boots the client once to
   own the origin, then the asserted route is the second load.
9. **The Event Log provider aborts a local host** on this workstation; filter it for `dotnet run`.
10. **Two `localStorage` keys are the client's**: `piq-theme` and `piq-session`. A new key is a decision, not a detail.

## 8. Definition of Done for the next wave

`AGENTS.md` §9 and §7's seam list, plus: the changed surface's acceptance evidence as a **render-check route with its
assertions** (or a named absence if the surface cannot render yet), no package and no CDN, no fabricated number, a colour
added to **both** palettes, and the panel's empty state still honest.

## 9. First three moves

1. **Record the session and its scope** (`DEC-` and the wave section with its master-table row), naming the screen or
   write path it will compose.
2. **Add the route's assertions before the screen** — or before the change that the route will prove — so the visual
   claim has its evidence from the first render.
3. **Pick the smallest real gap** in the chosen scope: a screen that composes existing reads (`WI-0139`), or the first
   half of the authoring path (`WI-0112`), each with its absence states named in the same decision.
