# UI Session — Kickoff brief

*Seed document for a **new session**: `Session: Stage-3-Wave-3.11` (proposed name — the session chooses its own with its own decision)*
*Prepared 2026-11-28, after `WAVE-3.10` closed · entry work item `WI-0180` (last allocated: `WI-0179`) · **not an authorization***

This is a seed, not a permission. Every session in this repository opens on a **Level-1 decision recorded as a `DEC-`**
(`DEC-110`, `DEC-117`, `DEC-123`, `DEC-125`, `DEC-126`, `DEC-127`, `DEC-128`): the human lead names the scope, and the
session writes its wave section **with** its master-table row before the first edit (`AGENTS.md` §7). The proposed
name above is a proposal; the state of the work it covers is `DEFERRED` until that decision exists.

**Suggested scope in one sentence:** the client's presentation, interaction and diagnostics — what the analyst sees and
how a failure is shown — on a platform whose API, schema and analytics are closed and must not be re-scoped.

## 1. Where the client stands today (verified 2026-11-28)

| Fact | Value |
| :--- | :--- |
| Build / suites | Release **0 warnings / 0 errors** · unit **662 passed** · integration **154 passed** |
| Deployment check | `pwsh -File tools/Invoke-HostedSmokeTest.ps1` → **14 claims**, exit 0 |
| Image | `piq/webapi:3.3.6` — API + the WASM client under `wwwroot` (**344 files**, `wwwroot` **241**) |
| The app | <http://localhost:5100> — the API serves the client from the same origin (`DEC-124`) |
| Theme | **light is the default**, dark one toggle away, stored per browser (`DEC-127`) |
| Session | **30-day development token**, one `piq-session` record restored before first paint, validated against `/api/security/me` (`DEC-128`) |
| Diagnostics | one bounded sink + a panel, collapsed until an issue, fed by failed calls and browser errors (`DEC-129`) |

**What the lead asked for in the sessions that produced this state, and got** (do not re-litigate): the served client
booting at all (`WAVE-3.6`), a light default (`DEC-127`), a session that survives a refresh (`DEC-128`), the banner
telling the truth after sign-in (`WAVE-3.9`), no duplicate "Sign in" in the drawer, the developer note out of the drawer,
the `SMOKE-ZZ` detail page rendering instead of a serializer message, and a diagnostics panel (`WAVE-3.10`).

## 2. What already exists — do not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| Shell and layout | `src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor` | — |
| Top banner (session state, theme toggle) | `src/PIQ.Client.Wasm/Shared/PiqTopAppBar.razor` | `PiqSessionContractTests` (subscribes and disposes) |
| Menu | `src/PIQ.Client.Wasm/Shared/PiqNavDrawer.razor` | `PiqSessionContractTests` (no duplicate sign-in) |
| Diagnostics panel | `src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`, `wwwroot/js/piq-diagnostics.js`, `PiqDiagnostics` in `PIQ.Client.Shared` | `PiqDiagnosticsTests` (6 facts) |
| Theme | `wwwroot/css/app.css` (`:root` light, `html[data-theme="dark"]`), `wwwroot/js/piq-theme.js`, `index.html` pre-paint script | `PiqThemeContractTests` (5 facts: equal colour tokens, no self-reference, one owner, charts follow) |
| Session | `PiqStoredSession`, `PiqSessionStorage`, `PiqSessionPersistence`, `wwwroot/js/piq-session.js` | `PiqSessionContractTests` (8 facts) |
| Charts | `PiqPriceChart` + `wwwroot/js/piq-price-chart.js` (TradingView), `PiqDimensionRadar` (hand-written SVG), `PiqReturnAttribution` (ApexCharts), `PiqRiskSurfaces` (Plotly), `PiqMermaidDiagram` + `wwwroot/js/piq-mermaid.js` | `PiqChartInteropContractTests`, `PiqMermaidInteropContractTests` |
| Pages | `Dashboard`, `Opportunities`, `OpportunityDetail`, `RiskSurfaces`, `ThesisMap`, `SignIn`, `NotFound`, and the four workbenches | — |
| CSS palette | 28 colour tokens, both themes: `--piq-bg`, `--piq-surface`, `--piq-surface-2`, `--piq-border`, `--piq-text`, `--piq-muted`, `--piq-accent`, the tone colours, `--piq-chart-*` | `PiqThemeContractTests` |

## 3. Decisions in force that bind UI work

| Decision | What it forbids or requires |
| :--- | :--- |
| `DEC-061`, `DEC-090` | The client is **package-free and read-only**: no component library, no bUnit, no write control |
| `DEC-083`, `DEC-069` | **No CDN** and no third-party origin: every asset ships in `wwwroot` |
| `DEC-035` | The client **computes no number**: every figure is served |
| `DEC-091`, `WI-0096` | **No render claim** without evidence; "it compiles" is not "it paints" |
| `DEC-108` | A new screen is its own decision, including its composition and its absence states |
| `DEC-127` | Light is the default; a colour must be a token defined in **both** palettes |
| `DEC-128` | The session record and its 30-day lifetime are development-only; production is the Entra flow (`WI-0097`) |
| `DEC-129` | Failures go to the one sink; the panel stays collapsed until something is wrong |
| `DEC-062` | No secret in the bundle, no token in a committed file |

## 4. Open UI items (all `PROPOSED` in the backlog)

| Item | Title | Why it matters |
| :--- | :--- | :--- |
| `WI-0096` | **Prove the client renders, not only that it compiles** | The gate for every visual claim in this session, and the only one that must be decided *first* |
| `WI-0114` | **Decide the component system** (or record the hand-written arm as the standard) | Every new screen re-litigates this until it is decided |
| `WI-0170` | Theme the ApexCharts and Plotly panels for dark mode | The two library panels keep their light palettes in dark mode |
| `WI-0112` | A thesis-authoring write path | The client is read-only; authoring is its own decision |
| `WI-0113` | A catalog read for the browser client | The catalogue viewer has nothing to bind |
| `WI-0115` | Serve the memory record's narrative | The narrative is recorded and indexed but not read |
| `WI-0139` | A risk workbench surface over the cohort reads | Composition, not arithmetic |
| `WI-0101`, `WI-0106`, `WI-0111` | Bundle and asset sizes (`PIQ.Domain` assembly, Plotly 5.08 MB, Mermaid 5.28 MB) | Every analyst downloads them |
| `WI-0104` | Simulate a scenario distribution, **or record that the platform does not** | An absence, not a feature |
| `WI-0109`, `WI-0110`, `WI-0088`, `WI-0093` | Small honest gaps: assumption dependency, event-to-expectation link, event identity, stable paging | Each is a sentence or a schema change |
| — | Screens for the risk-model, analogue and calibration routes | `DEC-108`'s precedent: a surface is a decision |

## 5. The first decision this session must take: how rendering is proved

Every UI item above runs into `DEC-091`: this repository refuses "it works in the browser" without evidence, and has no
browser in its gate. The session must answer that before it builds a screen, and the answer is a `DEC-` in the
`DEC-096` shape (what is used, its licence, its delivery, its disposal):

1. **A headless-browser harness** — Playwright or equivalent, driven from `tools/`, capturing a page's HTML and a
   screenshot for a named route. It is a tool dependency; it does not enter the client bundle.
2. **A recorded standard that HTTP + unit facts are the ceiling** — then every visual claim is out of bounds and the
   items above reduce to source contracts, which is honest but weak.
3. **A narrower harness** — for example one route per wave, checked by a scripted GET and a DOM assertion through the
   same headless tool, with the result written into the validation record as numbers.

The recommendation, if the lead wants visual work at all: option 1 with a small, pinned tool, and one recorded
screenshot per changed surface. That is a decision for the lead, not for the session.

## 6. Environment and verified commands

```powershell
docker compose up -d                                   # development group (postgres, catalog, rabbitmq)
pwsh -File tools/Start-HostedGroup.ps1                 # dev group + image + store + migrations + 14 claims
# the app: http://localhost:5100   (hard-refresh after every client build)

dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 662 / 0
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 154 / 0 (needs the development group)
pwsh -File tools/Invoke-HostedSmokeTest.ps1            # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                # 7 checks, exit 0
```

Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) and one development identity
(`analyst`, `pm`, `admin` — their `PIQ_DEV_*_PASSWORD` values). The session then survives a refresh for 30 days.

## 7. Traps that have already bitten

1. **Fingerprinted assets.** Every client build renames `_framework/*`; a tab open from before it requests files that no
   longer exist. Hard-refresh; a missing file is now a **404**, not a 401 (`WAVE-3.6`).
2. **Unknown extensions are served** (`BundleContentTypeProvider`): the ICU `.dat` file is the reason the client used to
   fail to boot. Do not "tidy" that provider away.
3. **Static files run before routing** (`WAVE-3.6`): moving `UsePiqClientBundle()` after `UseRouting` silently stops it
   serving, because a catch-all endpoint is selected during routing.
4. **The banner is a subscription** (`WAVE-3.9`): a component that displays session state must subscribe to
   `PiqSessionState.Changed`; a snapshot never updates.
5. **The panel attaches after the first render** (`DEC-129`): an error raised before the shell renders is not captured.
6. **No browser in the gate** (`DEC-050`, §5 above): `dotnet test` cannot start here, and a browser claim needs the
   decision from §5.
7. **The Event Log provider aborts a local host** on this workstation; filter it for `dotnet run` (see
   `docs/handoff/current-handoff.md` §2).
8. **Two `localStorage` keys are the client's**: `piq-theme` and `piq-session`. A new key is a decision, not a detail.

## 8. Definition of Done for this wave

`AGENTS.md` §9 and §7's seam list, plus: **a recorded answer to §5**, the changed surface's acceptance evidence (a
screenshot or a named DOM assertion once §5 is decided), no package and no CDN, no fabricated number, a colour added to
**both** palettes, and the panel's empty state still honest.

## 9. First three moves

1. **Record the session and its scope** (`DEC-` and the wave section with its master-table row), naming the render-evidence
   decision from §5 as the wave's first item.
2. **Take that decision** — before the first screen, because it changes what "done" means for everything after it.
3. **Pick the smallest real gap** with the evidence decision in hand: `WI-0170` (dark-mode chart palettes) is the smallest
   visual change that is currently wrong; `WI-0114` (the component-system decision) is the one that unblocks everything
   else; `WI-0112` (authoring) is the largest scope.
