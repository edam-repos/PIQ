# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam
passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still
need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-4-Wave-4.10..4.14` |
| **Wave range covered** | `WAVE-4.10` … `WAVE-4.14` — **Stage 4 complete**. Grouped at the lead's direction (2026-12-14): the stage's remainder in one session; `WAVE-4.13` was closed on 2026-12-13 and is not re-opened |
| **Work-item range** | `WI-0260` … `WI-0280` (delivered: `WI-0260`, `WI-0262`, `WI-0263`, `WI-0264`, `WI-0269`, `WI-0280`). **Next**: a **`Stage 5` planning session** — the backlog's wave table ends at Stage 4, so no next-wave item exists yet and no kickoff is written |
| **Wave status** | **`DONE`** — `WAVE-4.10` draws the measured shape over its bars; `WAVE-4.11` serves the board (one row per tracked ticker, every cell a number or its named absence, the two derived cells on the platform) and renders it; `WAVE-4.12` exports the six-section workbook as CSV (the `D12` path, no package); `WAVE-4.14` applies the control-spacing token to every audited cluster and **measures** it. Release **0/0** · unit **1090** · integration **248** · render **admin 24/179**, **analyst 22/128** · smoke **14** · seam **7** · image **`piq/webapi:3.4.3`** · **no migration** (16 / 55 tables) |
| **Last updated** | 2026-12-14 |
| **Where the current state lives** | **Start here, in this order:** (1) this file, top table; (2) `docs/architecture/PIQ-08-UI-Styling-Standard.md`; (3) `docs/backlog/backlog-index.md` — master table and the newest wave sections (`WAVE-4.10` … `WAVE-4.14`); (4) `docs/handoff/handoff-history.md` — one row per session, newest last; (5) `docs/handoff/decisions-log.md` — `DEC-001` onward, newest last (`DEC-187` is current); (6) `docs/validation/validation-index.md` — one section per wave (`WAVE-4.14` is the newest); (7) the closure records `docs/handoff/Wave-4-10.md`, `Wave-4-11.md`, `Wave-4-12.md`, `Wave-4-14.md`; (8) the code: `src/PIQ.Domain/Analytics/CupAndHandle.cs` + `RelativeStrengthIndex.cs`, `src/PIQ.Application/Analytics/ValuationBoardService.cs` + `ValuationWorkbookService.cs`, `src/PIQ.Client.Wasm/Pages/ValuationBoard.razor` + `Shared/PiqValuationPanel.razor`, `src/PIQ.Client.Wasm/wwwroot/js/piq-price-chart.js`; (9) the runnable system: `docker compose -f compose.hosted.yaml up -d --force-recreate api` then http://localhost:5100. **Current numbers:** Release **0/0** · unit **1090** · integration **248** · render **admin 24/179**, `analyst` **22/128** · smoke **14 claims** · seam **7** · image `piq/webapi:3.4.3` · **103 of 103 waves `DONE`**, **231 of 279 `*Status*:` lines `DONE`** (3 `IN PROGRESS`, 45 `PROPOSED`), `Stage 4` **22 of 22** waves |
| **Completed in this session** | **Stage 4's remainder, wave by wave.** `WI-0260`: the cup-and-handle overlay draws exactly the served points and levels, and nothing without a pattern. `WI-0262`/`WI-0263`: the board read and page, with the named absence in every cell it cannot serve, the two derived cells on the platform and a **Review** for a malformed set; a new pure RSI calculator. `WI-0264`: the six-section CSV export, deterministic, the `D12` path. `WI-0269`/`WI-0280`: the spacing token applied to every audited cluster and measured — gap 8px, adjacent 8px, rhythm 16px, detail 8px. Unit **1078 → 1090**, integration **246 → 248**, render **admin 23/166 → 24/179**, **analyst 21/115 → 22/128**, image **3.3.98 → 3.4.3** |
| **Next work item** | **None decomposed.** Stage 4 is complete; **a Stage 5 planning brief is written and awaits the lead's four decisions** — `docs/handoff/Stage-5-Planning-Brief.md` (the shape, the W5.1 authorization, `WI-0068`'s closure, and whether W5.0 may renumber). No code until they are answered |
| **Proposed next stage** | `Stage 4: Valuation Discipline (PIQ 09)` is **complete** (`DEC-173`): `WAVE-4.1` … `WAVE-4.19` all `DONE`. **`Stage 5` is proposed** — W5.0 the pool reconciled, W5.1 the first real user (deployability and identity), W5.2 real data; the agent runtime deferred to a named Stage 6. See `docs/handoff/Stage-5-Planning-Brief.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0151` | The runtime image — pinned, publish output only | `DONE` | `deploy/Dockerfile`, `tools/Build-PiqImage.ps1`: publish **103 files / 97 929 219 B** → `piq/webapi:3.3.0` (id `sha256:e0f6cac1…`, **131 339 416 B**); inside: **103 files / 97 929 219 B**, **0** `.cs`, **0** SDKs, no `.env`, `USER app` |
| `WI-0152` | The hosted group — system of record as a container, API beside it | `DONE` | `compose.hosted.yaml` (`piq-hosted`): `system-of-record` on **1435** with volume `piq_sor_mssql`, `api` on **5100**→8080, both healthy; joins the external `piq` network; every secret `${KEY:?}` |
| `WI-0153` | The hosted schema is the migration's | `DONE` | `dotnet ef database update` with `PIQ_SQLSERVER_CONNECTION` applied **8** migrations; `sys.tables` **36**, `__EFMigrationsHistory` **8**; the host's 47 = 36 + Hangfire's 11 (diff proved) |
| `WI-0154` | The hosted smoke test, recorded as numbers | `DONE` | `tools/Invoke-HostedSmokeTest.ps1`: `/health` **200**, tokenless **401**, analyst **403**, pm read **200** (`items=1 totalCount=1 symbol=SMOKE-ZZ`), token issuance **200**, seed **0**; second run `present`; with the API down it exits **1** |
| `WI-0155` | No secret in the image | `DONE` | **103 files × 8 credential values → 0 hits** over the publish output the image copies; `/app/.env` absent; 2 `appsettings*.json` hold **12** `${…}` placeholders |
| `WI-0156` | The runbook and the architecture record | `DONE` | `docs/architecture/PIQ-04-Container-Environment.md` §7 (switch taken) and §8 (hosted group runbook, migration, smoke, image, secrets, what is not there); every command in §8 was run |
| `WI-0157` | Prove the deployment changed no platform fact | `DONE` | Release **0/0**; unit **639/0**; integration **146/0**; migrations **8**; **no** `src/` or `tests/` file changed; client still **232 files** |
| `WI-0158` | The cloud arm — AKS/Container Apps, registry, ingress, Key Vault, tenant, identities, production DB | `PROPOSED` | `DEC-117` declined it for this wave; each piece is `Significant` and needs its own authorization |
| `WI-0159` | Serve the WASM client from the hosted host — closed by the refinement | `DONE` | Delivered as `WI-0161` … `WI-0164` (`DEC-123`, `DEC-124`): the bundle is in the image and the API serves it same-origin |
| `WI-0160` | One scheduler across replicas | `PROPOSED` | The hosted group disables Hangfire (`PIQ__Scheduling__Enabled=false`); N replicas would enqueue N copies |
| `WI-0161` | The host serves the bundle — static files, the SPA fallback, the named absence | `DONE` | `src/PIQ.WebAPI/ClientHosting/ClientBundleHosting.cs` + `Program.cs`; **6 integration facts** in `ClientBundleHostingTests` (shell at `/` with no credential, deep link, `/api/…` 404 JSON, API still 401, named absence without a bundle, `/health` still 200) |
| `WI-0162` | The bundle's address is the origin that served it | `DONE` | `src/PIQ.Client.Wasm/Program.cs` resolves a relative value against `HostEnvironment.BaseAddress`; the staged bundle carries `{"PiqApi":{"BaseAddress":"/"}}`; the committed development file still names `http://localhost:5100/` |
| `WI-0163` | The image carries both publishes | `DONE` | `tools/Build-PiqImage.ps1`: **103 API + 232 client** staged; image **335 files**, **157 973 174 B**, id `sha256:0ee9d3c4…`; **335 × 8 → 0 hits** |
| `WI-0164` | The refined deployment check and its record | `DONE` | `tools/Invoke-HostedSmokeTest.ps1` **9 claims**, twice; Release **0/0**; unit **639/0**; integration **152/0**; seam **7/0**; PIQ-04 §8; closure `docs/handoff/Wave-3-3-Refinement.md` |
| `WI-0165` | One command brings the hosted group up in the only order that works | `DONE` | `tools/Start-HostedGroup.ps1`: development group → `tsvector` schema → image → system of record → migrations → API → `/health` → **9 claims**, exit 0; second run converged (`No migrations were applied`, seed `present`); `-SkipSmoke` stops after `/health` |
| `WI-0166` | The host says which backing services it is bound to | `DONE` | `src/PIQ.WebAPI/Configuration/BackingServiceSummary.cs` + one startup line: `Backing services: system of record system-of-record,1433/PIQ_SystemOfRecord; search postgres/piq_digital_memory; catalog catalog-mssql,1433/PIQ_Catalog; agent bus rabbitmq at rabbitmq:5672` — host/database only, no credential; **4 unit facts** |
| `WI-0107` | The README's delivery state and test command predate the waves | `DONE` | `README.md` rewritten: names `WAVE-3.5` and points at this handoff instead of enumerating waves; `tools/Run-PiqTests.ps1` with the Debug prerequisite as the gate; SDK 11.0.100 and the Edam clone pinned; counts **643 / 152** |
| `WI-0108` | The migration count is one behind the database | `DONE` | `docs/validation/validation-index.md` § *Counting conventions*: both figures, both commands, the 2026-11-21 date of the eighth migration, the historical sections left as written, and the baseline **47 / 8** vs **36 / 8** |
| `WI-0167` | The programme close record and the current PIN | `DONE` | `docs/handoff/Programme-Close.md` (§1 scope + totals, §2 commands, §3 the 40 items in six themes, §4 risks, §5 next); `DEC-126`; the backlog PIN is now 2026-11-26 |
| `WI-0169` | The bundle's assets are served whatever their extension, so the runtime can boot | `DONE` | `ClientBundleHosting`'s `BundleContentTypeProvider` + static files registered **before** routing; `_framework/icudt_*.dat` **200** `application/octet-stream` (was 401), every extension in the bundle **200**; **2 new integration facts**; image `piq/webapi:3.3.6` |
| `WI-0168` | An unmatched asset path answers 404, not 401 | `DONE` | `MapPiqClientFallback` uses `{*path}` and answers a problem 404 for a file-like path with no file; `/missing.js` **404** (was 401); integration fact `AMissingAssetIsA404AndNotAnAuthenticationFailure` |
| `WI-0171` | The light palette, the dark palette and the default | `DONE` | `app.css` (`:root` light, `html[data-theme="dark"]` dark, 28 colour tokens each), `index.html` (light default + pre-paint script), `js/piq-theme.js`, the top-bar toggle; **5 unit facts** in `PiqThemeContractTests` |
| `WI-0172` | The chart engines follow the theme | `DONE` | `piq-price-chart.js` reads `--piq-chart-*` / `--piq-healthy` / `--piq-critical` and repaints on `piq-theme-changed`; `piq-mermaid.js` picks `dark`/`default` from the attribute and repaints stored diagrams; the four-export contract of each is unchanged |
| `WI-0173` | The session survives a refresh for thirty days | `DONE` | `PiqStoredSession` + `PiqSessionStorage`/`PiqSessionPersistence` + `js/piq-session.js`; `TokenLifetimeMinutes` 43200; restore validated against `/api/security/me`; **5 unit facts**; smoke lifetime claim **2592000 s** |
| `WI-0174` | The developer note leaves the navigation drawer | `DONE` | `PiqNavDrawer.razor` holds only the links; the `.piq-nav-note` rule is gone from `app.css` |
| `WI-0176` | The banner repaints when the session changes | `DONE` | `PiqTopAppBar.razor` implements `IDisposable`, subscribes to `Session.Changed`, re-renders and unsubscribes; **3 new unit facts** (the event, the subscription, the disposal) |
| `WI-0177` | The drawer drops the sign-in link | `DONE` | the drawer holds four links; sign-in stays in the banner and at `/signin` |
| `WI-0178` | The detail read binds the envelope it is answered with | `DONE` | `OpportunityDetail` + `GetOpportunityAsync` returning `body.Summary`; **2 regression facts** (the envelope binds; the old read throws) |
| `WI-0179` | A diagnostics sink and a panel that stays collapsed until something is wrong | `DONE` | `PiqDiagnostics` (200, newest first, counters), `PiqDiagnosticsPanel`, `js/piq-diagnostics.js`; **4 facts**; fourteenth smoke claim |
| `WI-0096` | Prove the client renders, not only that it compiles | `DONE` | `tools/Invoke-ClientRenderCheck.ps1` + `tools/client-render-check/check.mjs` (`DEC-131`): **6 routes / 21 assertions** per theme against the served image, a PNG per route, exit **2** for a missing browser; no package |
| `WI-0180` | The dashboard's attribution panel was bound to a literal string | `DONE` | `AttributionProblem="@attributionProblem"`; the render check asserts the Apex panel draws (it did not before), and that a toggle repaints it |
| `WI-0170` | The ApexCharts and Plotly panels in dark mode | `DONE` | palette from `--piq-chart-*` via `js/piq-chart-theme.js` + `PiqChartTheme`; both components rebuild options/layouts and recreate the chart on a palette key; **7 unit facts**; render evidence: light `rgb(91, 103, 115)` / dark `rgb(148, 163, 184)` labels, repaint proved both ways |
| `WI-0114` | The component-system decision | `DONE` | `DEC-132`: the hand-written arm is the delivery standard; `DEC-061` closed; a future system needs its own Level-1 decision |
| `WI-0181` | The diagnostics panel sits in the page and the reader expands it | `DONE` | `PiqMainLayout` renders it inside `main.piq-main`; the rule has no fixed positioning or stacking; render check asserts `static|in-main` and the expand/collapse (`aria-expanded`, the list/empty state); **1 unit fact** |
| `WI-0182` | An analyst adds an opportunity to investigate | `DONE` | closed by `WI-0193` (`DEC-144`): the onboarding route, the form, the refusals and the one-write amendment; host evidence `MSFT` with 63 sessions |
| `WI-0183` | The diagnostics panel docks to the bottom edge of the main panel | `DONE` | `main.piq-main` is a two-row column; the panel is flush, full width, `border-top` only; render check asserts `docked|full|static` and the expand/collapse; **1 unit fact** |
| `WI-0184` | Settings at the bottom of the drawer, in a modal | `DONE` | Settings is the drawer's last entry, in the bottom group (the group is pinned by `.piq-nav-diagnostics`'s `margin-top: auto` since `WI-0185`); `PiqSettingsDialog` with Appearance/Session/About, Escape/backdrop/Close; theme change observed inside the modal in both directions; no new storage key; **1 unit fact** |
| `WI-0185` | The diagnostics panel is reachable from the drawer, and says how to open it | `DONE` | **Diagnostics** entry above Settings with a count badge; one shared `PiqDiagnosticsView`; bar reads **Show**/**Hide**; render check opens it from the drawer and observes `aria-expanded`; **2 unit facts** |
| `WI-0186` | The theme control lives only in Settings | `DONE` | top bar has no theme button, module or subscription (`DEC-127` amended); the settings route still flips the theme and the chart colours still follow; **1 unit fact** |
| `WI-0187` | The diagnostics panel docks to the right edge of the window, and leaves the drawer | `DONE` | full-height right dock, `2.75rem` rail when closed, `min(24rem, 40vw)` open; `right|full-height|static` asserted; drawer entry withdrawn; **2 unit facts** |
| `WI-0188` | The top bar ends in a compact user menu with a one-word account | `DONE` | `PiqDisplayName.Short` (Analyst/PM/Admin/…); menu holds the full name, capability count and Sign out, closes on Escape/outside/sign-out; Sign in when signed out; **7 theory cases + 1 fact** |
| `WI-0189` | The agent-reasoning control follows the selection | `DONE` | disabled unless `Session.SelectedOpportunityId` is set, with a title that says why; `disabled=true` asserted on the list page |
| `WI-0190` | The diagnostics dock is fixed to the browser window's right edge | `DONE` | `position: fixed; top/right/bottom: 0`, `3rem` rail closed, `min(22rem, 40vw)` open; shell reserves `padding-right`; asserted `window-right|window-height|fixed` and the user menu uncovered |
| `WI-0191` | The dock starts below the banner, is titled Diagnostics, and clears its border | `DONE` | anchored in the workspace (`absolute; top/right/bottom: 0`), so it begins at the banner's bottom; the rail says **Diagnostics** only, with padding; counts are a status line inside; `.piq-main` reserves `3rem`; asserted `window-right|below-banner|to-bottom|absolute` |
| `WI-0192` | The diagnostics dock is an in-flow column and overlaps nothing | `DONE` | the workspace is a row of drawer, page and dock; the dock is `flex: 0 0 auto`, `3rem`/`min(22rem, 40vw)`, no `position` or `z-index`; asserted `window-right|below-banner|to-bottom|static` and the page ending left of it closed **and** open |
| `WI-0193` | An analyst can track a ticker: the onboarding route and the one client write | `DONE` | `POST /api/opportunities` (`Opportunity.Update`) resolves the symbol through the provider and records it via `ICanonicalIngestionService` with an empty id; 409/400/403/401/503/422; **Track a new opportunity** form on the list; host evidence **MSFT with 63 sessions**; `DEC-090` amended for this write |
| `WI-0194` | A trace level in Settings: failures, workflow or verbose | `DONE` | `DEC-145`: **Failures only** (default) / **Workflow** / **Verbose**, stored per browser under **`piq-trace`**; `PiqDiagnostics.TraceLevel` with `Trace`/`TraceVerbose`, one Info per successful call at the API boundary (method, `AbsolutePath`, status, elapsed ms), Verbose navigation + session lines; Info never evicts a failure; **18 unit facts**; render check `trace` / `trace-verbose` (Info entries beside **no issues**); image `piq/webapi:3.3.19` |
| `WI-0195` | Archive and restore a tracked ticker | `DONE` | `DEC-146`: `Opportunities.ArchivedAt`/`ArchivedBy` (9th migration, **36** tables, `IsActive` untouched) · `OpportunityQueryFilter.IncludeArchived` applied once in `OpportunityRepository.Apply` (page and total agree) · `POST …/archive` and `…/restore` under `Opportunity.Update`, **200** idempotent with the state, **404** unknown, **403** analyst, **401** anonymous · re-onboarding an archived symbol **restores** it (200, same id, one row, no provider) · `Tracked()` stops the reader and `MemoryMaintenanceJob` · client row action with confirmation, **Archive state** tag and **Show archived** filter, no new storage key; `DEC-090` amended · **17 unit + 7 integration facts**; render **13 routes / 80 assertions** per theme as `pm`; image `piq/webapi:3.3.20` |
| `WI-0198` | Copy one diagnostic group, or every group as the panel shows them | `DONE` | `DEC-148`: `PiqDiagnosticsText` (one owner of the copied text — `Entry`, `Group`, `All`, `Meta`) and `PiqDiagnosticBlock`; the bar reads **Copy all** and each group header has **Copy** (`data-action="copy-group"`); one `CopyAsync` and one browser bridge; the confirmation names the action (`Copied Archive SMOKE-ZZ.`); **6 text + 1 contract facts**; render **13 routes / 89 assertions** per theme as `pm`; image `piq/webapi:3.3.22` |
| `WI-0199` | A diagnostic call shows its whole request line, query keys and values included | `DONE` | `DEC-149`: `PiqDiagnosticEntry.Request` (`METHOD path?query`), `PiqApiClient.RequestLine` from `PathAndQuery`, `.piq-diagnostics-request` on its own grid row, `answered 200 in 41 ms` on the line above; the copy prints the same line; no body, header or credential traced; `DEC-145` point 4 and `DEC-147` point 5 amended inline; render `GET /api/opportunities?skip=0&take=50`, `request-separate`, `below\|1\|-1\|method`; image `piq/webapi:3.3.23` |
| `WI-0200` | Offer Archive/Restore only to an account holding `Opportunity.Update`, and record who archived | `DONE` | `DEC-146` points 1–3, executed: `PiqClientCapabilities` + `CanChangeTracking` gate (an analyst sees **Read only** and the capability named, not a button the server refuses); `Actor(http)` reads `http.User.ToSecurityPrincipal().Name`, so `ArchivedBy` is **Development Portfolio Manager** and onboarding provenance names the account; **3 UI contract facts**; analyst render `opportunities-read-only` at **12 / 71**; integration `ArchivedBy` asserted; image `piq/webapi:3.3.24` |
| `WI-0201` | The decision, the capability gate, and a thesis statement you can save | `DONE` | `DEC-150`: `PiqClientCapabilities.ThesisModify` · `ThesisSubmission.From`/`Draft` (children travel through with their ids) · `PiqApiClient.SaveThesisAsync` over `POST /api/thesis` (third client write) · the workbench editor gated on `Thesis.Modify`, `.piq-thesis-readonly` for an analyst · **5 unit facts**; render **14 / 92** as `pm`, **13 / 73** as `analyst`; host probe `pm` 200 + 1 revision by *Development Portfolio Manager*, `analyst` 403; image `piq/webapi:3.3.25` |
| `WI-0202` | The thesis moves through its lifecycle from the page | `DONE` | `DEC-150`: `ThesisTransitionSubmission` (state as a name) + `TransitionThesisAsync`; the workbench's select of the recorded moves, the reason field and **Move thesis**, gated on `Thesis.Modify`; 409/400/403 shown as their reasons; **4 unit facts**; render **14 / 95** as `pm`, **13 / 75** as `analyst`; host probe `Created → Validated` 200 with the history line, analyst 403; image `piq/webapi:3.3.26` |
| `WI-0203` | An assumption is challenged with recorded evidence | `DONE` | `DEC-150`: `ThesisEvidenceSubmission` + `RecordAssumptionEvidenceAsync`; the per-assumption form (status, confidence, date) with the date guard; probe `Unverified/55 → Challenged/35`; analyst 403; render asserts it as `pm` and its absence as `analyst` |
| `WI-0204` | An expectation is submitted, and its outcome recorded | `DONE` | `DEC-150`: `ExpectationSubmission`/`ExpectationOutcome` + `SubmitExpectationAsync`/`RecordExpectationOutcomeAsync`; the forms under the bands, the outcome only for an `Open` row; probe `Revenue/100` → `Open`, `105` → `Exceeded`/variance 5; the governance state is re-read, no band derived |
| `WI-0205` | Prove the authoring path where it matters | `DONE` | unit **766**, integration **165**, render **14 / 100** as `pm` and **13 / 77** as `analyst`, smoke **14 claims**, seam **7**, image `piq/webapi:3.3.27`; closure `docs/handoff/Wave-3-26.md` |
| `WI-0206` | A tracked ticker's statements, bars and snapshot can be refreshed on request | `DONE` | `DEC-151`: `OpportunityRefreshService` + `POST /api/opportunities/{id}/refresh` under `Opportunity.Update`, `RefreshOpportunityAsync` and **Refresh this ticker** on the detail page gated on the capability, reporting per-source counts and refusals; **3 unit + 3 integration facts**; render **15 / 101** as `pm`, **14 / 78** as `analyst`; probe on MSFT **200** (`profile 1`, `bars 5`) with `WI-0207`/`WI-0208` logged; image `piq/webapi:3.3.28` |
| `WI-0209` | The app names which data sources the host can use, and every connector reaches the router | `DONE` | `DEC-151`: `GET /api/connectors` (`Opportunity.Read`) + Settings **Data sources**; **every connector registered with `AddSingleton`** (`TryAdd` had hidden the SEC, FRED, Finnhub and RSS from the router); **1 registration + 3 unit + 2 integration facts**; render **15 / 104** as `pm` (SEC not configured, Yahoo configured), **14 / 81** as `analyst`; probe flips `SEC_USER_AGENT` on and off; image `piq/webapi:3.3.29` |

| `WI-0248` | The spectrum and the probability-weighted composite | `DONE` | `ValuationSpectrumCalculator` (`src/PIQ.Domain/Analytics/ValuationSpectrum.cs`, `DEC-184`): the composite is `Σ wₘ vₘ / Σ wₘ` over the methods that produced a value **and** carry a weight, serving `MethodCount` **and** `WeightedShare`; the multiples enter **once** per scenario (P/E → P/S → EV/EBITDA, never averaged together); the weighted value is `Σ pₛ cₛ / Σ pₛ` with `ScenarioCount` and `ProbabilityMass`; dispersion is the **weighted** standard deviation about it; range is `[min, max]`; disagreement is `max − min` over the base case's methods as an amount and a percentage with its count; the floor is carried at weight **0** and outside the arithmetic; a weight or probability set that does not sum to one is **refused before any arithmetic**; the fingerprint covers the set, the aggregates and the cohort's medians but **not** the last close. **21 unit facts** (four methods → **125**, two → **150** at a share of 0.8, one → **300** at 0.4, dispersion **48.9898** where an unweighted deviation would be 50, disagreement **20/100 = 20%**, refusals naming **1.5** and **1.25**, the floor at **200** out, one fingerprint for two runs). No route, no table in this item |
| `WI-0249` | The recorded assessment row and its read | `DONE` | `ValuationAssessment` + `ValuationAssessmentConfiguration` + **migration 14** (`20261214111835_WAVE45_ValuationAssessments`): one immutable row with the set **id and version**, the three composites, the weighted value, the count/mass, dispersion, range, disagreement and its count, the floor, `SpectrumJson` (every recorded method reading), the evidence fingerprint, the rationale, the author and the instant. The set is named, not joined (no second cascade path). `ValuationAssessmentService`: verifies the read set is still current (**409** asking for a re-run), **409** with the reason when no set is recorded, **400** on a blank rationale; writes no score, no expectation, no thesis state. Routes `POST …/valuation/assessment` (`Analytics.Execute`) and `GET …/valuation` (`Opportunity.Read`). **5 integration facts** on the real store: base **491.7153** (0.4 × 900 + 0.4 × 316.5382 + 0.2 × 25.50), floor **200**, a second run as a **second row** with the same fingerprint, 409/400/404/401, and the score and expectation count unchanged |
| `WI-0289` | The refresh-budget facts read a probe day (discovered by this wave's gate) | `DONE` | `RefreshBudgetBasisTests` read the **real** day while asserting its own label appeared in a refusal that names only the **three largest** labels of that day; on a day whose shared store held three busier labels it failed for a reason the code never had (**233 passed, 1 failed**). Both facts now take a `ProbeTimeProvider` fixed at `2031-03-04T12:00Z`, seed at it and read its window: **2 passed** in isolation, **234 / 0** in the suite. No `src/` change |
| `WI-0250` | The margin of safety and the maximum price | `DONE` | `ValuationMaximumPriceCalculator` (`src/PIQ.Domain/Analytics/ValuationMaximumPrice.cs`, `DEC-185`): `composite × (1 − margin)` at the recorded weighted value **and** at each scenario composite (491.7153 at 20% → **393.3722**; 400/491.7153/600 → **320.0000 / 393.3722 / 480.0000**), carrying the composite each multiplied; the distance is `(maximum price − last close) / last close` as an amount, a percentage and a **direction word** (`below` at 400 → **−6.6278 / −1.6570%**; `above` at 350 → **+43.3722 / +12.3921%**; `level` on equal numbers), with an **absence** rather than zero when no close is recorded; the bands are **text** (10–15% / 25–35%, never applied); the disclosure travels on every answer; the margin is refused outside `(0, 1)` — at authoring with **400** naming `marginOfSafety` (band narrowed from `DEC-179`'s `[0, 1)`) and again in the arithmetic, served as a named refusal. `GET …/valuation` derives it on every read from the row, the margin of the set the row **names** and the record's close. **18 unit facts** + **2 integration additions**; no table, no migration, no route |
| `WI-0251` | The staged plan: tranches and instalments, never an order | `DONE` | `ValuationExecutionPlan` + `ValuationExecutionPlanConfiguration` + **migration 15** (`20261214115921_WAVE46_ValuationExecutionPlans`): one immutable row with `Shape` ∈ {`Tranches`, `Instalments`}, the ladder as `TranchesJson` (allocation, absolute price, authored discount), the instalment terms as columns, the **stored** `NotAnOrderStatement`, and the named inputs (assessment, set id and version, weighted value, margin, last close **and session**); every decimal declares `HasPrecision`, nullable included. `ValuationPlanRules` (pure): allocations sum to 100% within 0.0001 (33/33/24 → refused naming **90**), prices positive and strictly descending, a cadence from four named values, a positive count, the shapes never mixed, and each rung's price equal to `weighted × (1 − discount)` within 0.0001 (**401** where 20% implies **400** is refused). `ValuationExecutionPlanService`: **409** for no assessment, a non-latest assessment (naming both) or no weighted value; **400** with every refusal; a second plan a second row. Routes `POST`/`GET …/valuation/plan` (`Thesis.Modify` / `Opportunity.Read`). **22 unit + 5 integration facts** |
| `WI-0252` | The valuation panels | `DONE` | `PiqValuationPanel` (`src/PIQ.Client.Wasm/Shared/PiqValuationPanel.razor`): the workbench zone binds the recorded spectrum (three scenario rows with each method's reading, weight and value), the maximum price with the last close and the **distance as a direction word**, the **nine-cell grid**, the ladder with its not-an-order field, the provenance footer and the disclosure, and the compact block on `OpportunityDetail` (base composite, maximum price, close, distance, link) — computing nothing (`DEC-035`). The assumption form is gated on `Thesis.Modify`, seeded from the recorded set and posts a whole version; an account without the capability sees `.piq-valuation-readonly` naming it. The range strip is a hand-written SVG over the tokens, in one block of `.piq-valuation*` classes. `PiqApiClient` gained five reads/writes; `ValuationContracts.cs` mirrors every served field. **3 unit facts** (`ValuationSurfaceContractTests`): the read binds, eight types are at parity with the server, and **no client valuation method returns a number**. No package, no migration |
| `WI-0253` | The surface's evidence | `DONE` | `tools/Invoke-ClientRenderCheck.ps1` gained two routes (`workbench-valuation`, `detail-valuation`) and seeds the set, the assessment and the plan through the platform's own routes (the plan's prices are the recorded weighted value less the authored discounts); `tools/Seed-RenderFixture.ps1` gained one recorded fiscal year so the methods have a base. **Admin 23 routes / 162 assertions**, exit 0 — three scenario rows, the margin block, the distance, the SVG strip, **nine cells with exactly one base cell**, three ladder rungs, the not-an-order text, five provenance entries and the form. **Analyst 21 / 111**, exit 0 — the panel renders, the disclosure reaches a reader, no form, the capability named. A PNG per route. The gate caught its own defect: `data-base="True"` rendered instead of `true`, corrected in image `3.3.96` |
| `WI-0290` | The sensitivity grid is served beside the assessment (discovered) | `DONE` | `WI-0253` names the grid's nine cells and no route carried them: `SpectrumJson` stores each method's value, not its cells. `ValuationSensitivityModel` + `ValuationAssessmentRead.Sensitivity` + `ValuationAssessmentService.SensitivityAsync` derive the base case's grid on read from the record and **the set version the assessment names** (via `IValuationMethodInputService`'s new version-aware read), with a named absence when the inputs cannot be assembled. The integration fact asserts nine cells, one base cell, and that the base cell **equals the recorded DCF's own value**. No table, no migration |
| `WI-0254` | What changed, and what did not | `DONE` | `ValuationComparisonCalculator` (`src/PIQ.Domain/Analytics/ValuationComparison.cs`, `DEC-186`): the latest two recorded assessments compared — every method value joined by scenario and method with old/new/delta (DCF **316.5382 → 320.0000**, delta **3.4618**), the two set versions diffed **parameter by parameter** (`marginOfSafety 0.15 → 0.2`, `scenarios[Base].discountRate 0.1 → 0.11`), and the close on its own because the evidence fingerprint excludes it: **400 → 420** is **5.0000%** up with *no method's value changed*, and identical fingerprints, set and close answer **Nothing changed** in a sentence. `ValuationAssessments.LastClose`/`LastSession` + **migration 16** (`20261214133758_WAVE48_AssessmentClose`) record the close each row saw, still outside the fingerprint. Derived on every read; no subscription, no alert. **9 unit + 3 integration facts**; **4 render assertions** per identity |
| `WI-0255` | The external figure stays external | `DONE` | `ExternalTargetModel` on the read: `MarketStatistics.TargetPrice` quoted as **external** with the source and retrieval instant from the **ingestion record** that wrote the snapshot (`fixture-provider / consensus`, `2026-01-06T12:00Z`), one label — *External: … it never enters the composite* — and a **named absence** when there is no snapshot or no positive target. The composite cannot read it (no target field on `ValuationAggregates`/`ValuationMethodInputs`), and recording a snapshot changes neither the weighted value nor the evidence fingerprint. `WAVE-4.6`'s name contract **refined**: *target* may appear only with *external*. **1 integration fact**; **2 render assertions** per identity |
| `WI-0257` | The cup-and-handle rule set, with every tolerance attributable | `DONE` | `CupAndHandleRuleSet` (`src/PIQ.Domain/Analytics/CupAndHandle.cs`, `DEC-187`): identity `cup-and-handle`, version **1**, a content fingerprint and **16 tolerances**, each with a value and a source — the document's five exact (retracement **0.33 / 0.50**, breakout volume **1.40**, stop **0.05 / 0.08**) and the platform's eleven (depth **0.08**, cup sessions **35**, symmetry **0.05**, U-shape **0.15** and **5**, uptrend **0.10**, handle **3–26**, volume ratio **1.00**, window **120 / 40**). `With(name, value)` is a new rule set with a new fingerprint; a detection carries every value it used |
| `WI-0258` | The detector: a state, the geometry, and the first condition that failed | `DONE` | `CupAndHandleDetector`: pure over the bars and the rule set — rims (the right rim excluding a bar already closed above the left), bottom, depth, U-shape count against the **depth**, prior uptrend, handle, pivot cleared by a close on the breakout volume — returning `CupForming` / `HandleForming` / `PivotCleared` / `NotAPattern` with the **first** failed condition in a fixed order (depth → symmetry → cup length → U-shape → uptrend → retracement → volume → length). A short series is a **named absence**. **15 unit facts** (V base, 60% retracement, rising volume, shallow base, asymmetry, no uptrend, the three states, the short window, the fingerprints) |
| `WI-0259` | The projections and the boundary | `DONE` | `GET /api/opportunities/{id}/technical/cup-and-handle` (`Opportunity.Read`): the state, geometry, projections, rule set with every tolerance and its source, and a **bars fingerprint**; target = `pivot + depth` exactly (**112 = 100 + 12**), stop **0.055** in band and 0.10 reported **out of band rather than adjusted**, statement says *not an instruction*. Boundary structural: no valuation input carries a pattern, no calculator takes one. **3 integration facts** (the 120-session series on the real store, the short-record absence at 2 sessions, 404/401); **no migration, no package** |
| `WI-0260` | The shape drawn over the bars it was measured on | `DONE` | `PiqCupAndHandleOverlayProjection`: four served points and two levels, or **null** for `NotAPattern`/absence; the chart draws it as a third payload. **4 unit facts**; render **admin 24/169** |
| `WI-0262` | The board read: one row per tracked ticker, in one payload | `DONE` | `ValuationBoardService` + `GET /api/valuation/board`: one row per ticker, every cell a `BoardCell`, the two derived cells on the platform, a **Review** for a malformed set, the 50/200 distances and a pure **14-session RSI**. **2 integration facts** |
| `WI-0263` | The board page | `DONE` | `Pages/ValuationBoard.razor` (`/valuation`): 16 columns, an SVG strip per row, the technical context and the tiers; **1 parity fact**, **6 render assertions**; **admin 24/175**, **analyst 22/124** |
| `WI-0264` | The recorded assessment as a workbook in the sample's six-sheet layout | `DONE` | `GET …/valuation/export` (`text/csv`): the six sections, the sums stated and refused when they do not hold, deterministic bytes, **409** without an assessment; no package (`D12`) |
| `WI-0269` / `WI-0280` | The spacing rule applied and measured | `DONE` | the token on every audited cluster; four render assertions: **gap 8px**, **adjacent 8px**, **rhythm 16px**, detail **8px**; **admin 24/179**, **analyst 22/128** |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-4.5` is the newest). Wave closure:
`docs/handoff/Wave-4-5.md`. The client's earlier evidence stays under the sections each wave wrote; decisions
`DEC-140` … `DEC-184` and `DEC-117` … `DEC-139` are in `docs/handoff/decisions-log.md`.

## 2. Verification Commands

```powershell
dotnet --version                                 # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors

# A build server is not required. If a sandbox denies the pipes the default build servers use, the whole solution
# builds in-process with the flags above (verified 0/0 on 11.0.100, 2026-11-26). A denied pipe otherwise shows up as
# MSB3883 or as "Build FAILED … 0 Error(s)" with no project output.
# `dotnet test` CANNOT start the VSTest host (Win32Exception (5) at Process.GetOrOpenProcessHandle — a process-handle
# denial, not a pipe); the supported gate is tools/Run-PiqTests.ps1 (WI-0073, DEC-050), which runs the tests in-process.
# It executes tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST and read the printed build timestamp — a green
# Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 1090 passed / 0 failed → verified 2026-12-14
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 248 passed / 0 failed → verified 2026-12-14

# The render gate (DEC-131): a browser, because a page is not a build. The host must be serving the client.
pwsh -File tools/Seed-RenderFixture.ps1                 # once per disposable store: bars, attribution, contracts
pwsh -File tools/Invoke-ClientRenderCheck.ps1           # 22 routes / 128 assertions, exit 0 (light, analyst)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm             # 17 routes / 114 assertions, exit 0 (light)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin          # 24 routes / 179 assertions, exit 0 (catalog, groups, tables, collapse, timeline, fill, assess, valuation)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark # 15 routes / 107 assertions, exit 0 (dark)
# Exit 2 means no supported browser was found (named absence, never a pass); exit 1 names the route that failed.
# The two archive routes (WAVE-3.21) need Opportunity.Update, so a run as `analyst` names the absence and skips them.

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
# The two-origin development loop: -BaseUrl http://localhost:5002 -ApiBaseUrl http://localhost:5100
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

**Release markers.** Each is an annotated tag, local and reversible; nothing has been pushed (`DEC-126`).

| Tag | Commit | What it marks |
| :--- | :--- | :--- |
| `v0.3.0-stage3` | `83e9c07` | the programme close (`WAVE-3.5`) |
| `v0.3.1-stage3` | `59e7c66` | the served-client boot fix (`WAVE-3.6`) — the state where the client loads |
| — | `1725c02` | the light theme (`WAVE-3.7`), later than both markers |

**The hosted group (WAVE-3.3).** The development group must be up first (postgres, catalog, rabbitmq), then:

```powershell
pwsh -File tools/Start-HostedGroup.ps1              # the whole check, in order: groups, schema, image, migrations, 9 claims
pwsh -File tools/Build-PiqImage.ps1                 # or the pieces: publish + build piq/webapi:3.4.3; prints id, size, digest
docker compose -f compose.hosted.yaml up -d         # system-of-record (1435) + api (5100)
# the schema is applied by an operator, never at startup:
$env:PIQ_SQLSERVER_CONNECTION = 'Server=localhost,1435;Database=PIQ_SystemOfRecord;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=True;'
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
pwsh -File tools/Invoke-HostedSmokeTest.ps1         # 200 / 401 / 403 / 200, six claims, exit 0
docker compose -f compose.hosted.yaml down -v       # destroys the disposable store — irreversible, safe by design
```

**Starting the API under a confined sandbox.** The default logging stack includes the Windows Event Log, whose source write
is denied here, so the host aborts at its first log line with `Win32Exception (5)`. Filter that provider out for a local run:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle or the image carries a secret —
after the refinement the image's **335 files** were scanned for all **8** credential values (0 hits). No chart, diagram or
workbench asset comes from a CDN. Deep links are answered by the SPA fallback: `/dashboard/{id}` **200**,
`/surfaces/{id}` **200**, `/thesis-map/{id}` **200**, `/opportunities/{id}` **200**, `/workbench/screening` **200**,
`/workbench/memory` **200**, `/workbench/thesis/{id}` **200**, `/workbench/risk/{id}` **200**.

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **55 tables and 16 applied migrations** on the
development host and on the hosted group alike; neither carries a Hangfire table today, so the two counts agree):

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
sqlcmd -S localhost -E -d PIQ_SystemOfRecord -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"
# Do NOT pass a `sa` password to the host instance: it accepts no SQL login ("Login failed for user 'sa'").
```

Search engine, memory and the agent bus (the compose group) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres 5432, catalog-mssql 1434, rabbitmq 5672, one-shot PIQ_Catalog init
docker compose ps                        # all long-running services healthy
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
docker exec piq-rabbitmq rabbitmqctl -q list_queues -p piq name messages   # 16 piq.agent.tests.* queues, 0 messages
```

The statistical and calibration surfaces, end to end (Development; `pm` holds `Risk.Execute` and `Thesis.Modify`, the
analyst holds `Analytics.Execute` only):

```bash
curl -s ... /api/analytics/risk-model?ids={id},{id}&window=20&horizon=10   # Risk.Execute: fit, split, error, estimates
curl -s ... /api/opportunities/{id}/analogues?window=20&horizon=10&count=5 # Analytics.Execute: recorded neighbours
curl -s -X POST ... /api/analytics/moif/calibration?ids={id},{id}          # records a proposal; applies nothing
```

## 3. What Exists Now

```
PIQ.slnx · global.json (SDK 11.0.100 / latestPatch, DEC-077) · Directory.Build.props (C# 13, nullable,
                          warnings-as-errors) · compose.yaml (postgres, catalog-mssql, rabbitmq) ·
                          compose.hosted.yaml (system-of-record 1435, api 5100 — WAVE-3.3; image 3.3.93) · .env.example
deploy/Dockerfile        the runtime image: aspnet:10.0, API at the root + client under wwwroot, non-root, 8080 (DEC-121, DEC-124)
tools/Build-PiqImage.ps1 publish + build + digest          tools/Invoke-HostedSmokeTest.ps1  the four facts (DEC-122)
src/PIQ.Domain/          Models (28 canonical files) · Security · Connectors
                         Interfaces (… IOpportunityBarRepository (ReadRecent/ReadAll), IOptionChainRepository,
                                     IPortfolioRiskRepository, IOpportunityLifecycleRepository (archive/restore — DEC-146))
                         Analytics/ (… RecordedBarSeries, RecordedOptionChain, ForecastVarianceCalculator,
                                     MovingAverageSeries, BacktestRuleSet, RecordedBacktest, BacktestEngine,
                                     CorrelationMatrix, SectorConcentration, OptionChainExposure, ModelTrainingSet,
                                     RidgeRegression, RiskModelEvaluation, AnalogueDiscovery, MoifWeightSet,
                                     MoifCalibrationCalculator, ValuationInputs, ValuationAssumptionRules,
                                     ValuationMethodInputs, DiscountedCashFlow, PeerMultiples, PeerMultiplesCalculator, ValuationMaximumPrice, ValuationPlanRules, ValuationSensitivity, ValuationComparison, CupAndHandle,
                                     DividendDiscountAndAssetFloor, ValuationSpectrum)
src/PIQ.Client.Shared/   package-free (DEC-132): 14 read methods + 2 lifecycle writes (onboard, archive/restore — DEC-144, DEC-146), the diagnostics sink (activities and the route field — DEC-147), the payload contracts, PiqTraceLevel, PiqChartGeometry, PiqChartPalette …
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ · Guardrails/ · Roles/ · Tools/ · Runtime/ ·
                         Bus/ (IAgentMessageBus, AgentBusOptions, AgentMessageLedger, InProcessAgentMessageBus,
                               AgentBusTurnPump) · Collaboration/ · AddPiqAgentEngine
src/PIQ.Messaging.RabbitMq/  MassTransit 8.5.7 + MassTransit.RabbitMQ 8.5.7 (DEC-096)
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, the entity configurations, 16 migrations;
                         Repositories/) · Search/ · Catalog/ · Configuration/ (DotEnvFile, EnvironmentPlaceholders,
                         SqlServerDbContextDesignTimeFactory) · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ (query, onboarding, archive/restore — DEC-146) · Financials/ · Thesis/ ·
                         Scheduling/ (TrackedOpportunities — the one 'tracked' predicate) · Analytics/ ·
                         Memory/
src/PIQ.WebAPI/          Program.cs (security, CORS, persistence, agents + bus transport, search, catalog, connectors,
                                     scheduler, client bundle; the 501 names WI-0092/95/91) · Security/ · Contracts/ ·
                         Scheduling/ · ClientHosting/ (ClientBundleHosting) ·
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                     Memory, ForecastVariance, BarSeries, OptionChain, Backtest, RiskAnalytics,
                                     OptionExposure, RiskModel, CohortQuery)
src/PIQ.Client.Wasm/     Layout/ · Shared/ · Components/ · Pages/ · Services/ (PiqSessionStorage, PiqSessionPersistence,
                         PiqTraceStorage, PiqTracePreference, PiqChartTheme) · wwwroot/js (theme, trace level, chart palette, session, price chart, mermaid, diagnostics, vendored assets)
tests/PIQ.UnitTests/     1090 tests     tests/PIQ.IntegrationTests/ 248 tests
docs/architecture/       PIQ-02 (×2 + Agent-Message-Bus), PIQ-04 (§8 hosted group and the served client), PIQ-05, PIQ-06, PIQ-07,
                         PIQ-08 (the UI styling standard), PIQ-09 (the valuation design, §3.6 as built)
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 · piq-test-runner/ · Build-PiqImage.ps1 ·
                         Start-HostedGroup.ps1 · Invoke-HostedSmokeTest.ps1 · Seed-RenderFixture.ps1 ·
                         Invoke-ClientRenderCheck.ps1 + client-render-check/ (DEC-131)
docs/handoff/            Wave closures … Wave-4-3 … Wave-4-14 ·
                         Wave-3-26-Kickoff.md (the next session's seed — the rest of the thesis document) ·
                         Wave-3-36-Kickoff.md (the seed after it — purge, unauthorized) ·
                         UI-Session-2-Kickoff.md (the broader UI track) ·
                         Programme-Close.md (the hand-over) · Post-Stage-3-Decision.md ·
                         decisions-log (DEC-001 … DEC-187)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The hosted group is a deployment check, not an environment** (`DEC-117`). It proves the image runs and answers;
  it creates nothing in any cloud, pushes nothing to a registry and claims no production topology.
- **Two compose projects, one network.** `compose.yaml` is development (host SQL instance, integrated security);
  `compose.hosted.yaml` is the check (containerised store on 1435, `sa` from `.env`). Neither replaces the other
  (`DEC-118`) — and the split is what keeps `down -v` on the hosted project from reaching the development volumes.
  The hosted group **borrows** the development search, catalog and broker; the API names those bindings at startup
  (`WI-0166`) and §8.7 of `PIQ-04` records the trigger that would make it self-contained (`DEC-125`).
- **One command starts the check.** `tools/Start-HostedGroup.ps1` encodes the only order that works and is
  idempotent (`WI-0165`); the individual commands remain documented for a partial run.
- **The migrated schema is 36 tables.** The host's 47 includes Hangfire's 11 runtime tables; the hosted group
  disables the scheduler, so it has the migration's schema and no job runner's (`DEC-118`, `WI-0160`).
- **The API never migrates at startup.** `dotnet ef database update` is an operator step; a skipped migration makes
  the first read fail loudly instead of half-applying under a running host.
- **The image is built in two documented steps, not one.** The compile references the sibling `Edam` checkout, which
  no build context can carry; `tools/Build-PiqImage.ps1` publishes **both** projects, stages the client under
  `wwwroot`, rewrites its API address to `/`, then builds (`DEC-121`, `DEC-124`). A bare `docker build` on the
  repository root is not supported, and that is recorded rather than papered over.
- **One origin serves both the API and the client** (`DEC-124`). When the image carries a bundle, `/` answers the
  shell, a deep link answers the same shell through the SPA fallback, and a path under `/api` stays a JSON 404 — the
  shell is never served over an API path. Static files are served **before** the application-token checkpoint, because
  an asset download carries no platform credential (`DEC-062`'s preflight precedent).
- **The development session is durable for thirty days** (`DEC-128`). Both tokens live in one `localStorage` record
  (`piq-session`), restored before the first render and validated once against `/api/security/me`; it is cleared on an
  HTTP refusal, on expiry, on sign-out or when the record cannot be parsed. `PiqCredentials.IsSignedIn` honours the
  expiry, so a month-old token reads as signed out everywhere. This supersedes `DEC-062`'s "nothing in browser storage"
  **for the development identity model only** — production is still the Entra flow (`DEC-017`, `WI-0097`), and rotating
  `PIQ_LOCAL_DEV_SIGNING_KEY` invalidates every stored session at once.
- **Light is the default; dark is one click away** (`DEC-127`). Both palettes are the same 28 colour tokens — `:root` is
  light, `html[data-theme="dark"]` is dark — a stored choice is applied before the first paint, and `js/piq-theme.js`
  owns the attribute and the `piq-theme-changed` event. A colour added to one palette only is a defect
  (`PiqThemeContractTests` compares the token sets). The OS preference is deliberately ignored.
- **Both chart libraries follow the theme, and both are recreated when it changes** (`WI-0170`). The price chart, the
  radar and the diagram engine repaint in place; ApexCharts and Plotly are configured from C#, so their options and
  layouts are rebuilt from `PiqChartPalette` and the library chart is recreated through a palette key — neither repaints
  from a changed options object alone. The key must describe the chart that is actually drawn; a dark-first page whose
  key stayed `light` did not repaint, and the render check caught it.
- **The render check is a tool, not a suite** (`DEC-131`). `tools/Invoke-ClientRenderCheck.ps1` drives the installed
  browser over the DevTools protocol with Node built-ins; it needs a browser, exits **2** when it has none, writes a PNG
  per route, and its numbers go into the validation record rather than into `Run-PiqTests.ps1`.
- **The render fixture is not data** (`DEC-118`'s posture). `tools/Seed-RenderFixture.ps1` writes eight bars, one
  reconciling attribution and six contracts onto `SMOKE-ZZ` in the disposable container; `down -v` deletes them.
- **The diagnostics panel is an in-flow column of the workbench** (`DEC-129`, `DEC-141`, `DEC-142`, `DEC-143`). The
  workspace is a row of the drawer, the page and the dock, so the dock sits at the window's right edge, starts below the
  banner, runs to the window's bottom and **cannot cover the page** — no `position`, no `z-index`, no reserved padding.
  Closed it is a `3rem` rail (dot, the single word **Diagnostics**, chevron, with padding); open it is `min(22rem, 40vw)`
  and the page reflows beside it.
- **The client has exactly three writes: onboarding, the archive lifecycle, and the thesis statement** (`DEC-144`,
  `DEC-146` and `DEC-150`, each amending `DEC-090` for that call only; the amendment paragraph is inside `DEC-090`). `POST
  /api/opportunities` requires `Opportunity.Update`; the server resolves the symbol through the configured market-data
  provider and records it through `ICanonicalIngestionService` with an empty identifier — the create-on-resolve mode — so
  ingestion remains the only hand that mints a row. The actor travels as `onboarding:{principal}` in the provenance; a
  duplicate is 409 with the existing id, a malformed symbol 400, a host with no provider 503, a provider refusal 422. The
  **Track a new opportunity** form sits at the top of the opportunities page, and the screening workbench points at it.
  `POST /api/opportunities/{id}/archive` and `…/restore` also require `Opportunity.Update` and answer **200** with the
  current state (idempotent), **404** only for an unknown id. `POST /api/thesis` requires `Thesis.Modify` and saves the whole thesis document, recording a content
  revision against the principal; the workbench offers that form only to an account holding the capability, and its recorded
  assumptions, risks and catalysts travel through unchanged (the route replaces the draft). The lifecycle, assumption-evidence
  and expectation writes are `WAVE-3.25`.
- **"Remove" is Archive, not Delete** (`WI-0195`, `DEC-146`). An archived ticker leaves the default list and its count, the
  scheduled jobs stop polling it, and its recorded history stays readable by id; **Restore** brings it back with the same
  identifier and the unique symbol index guarantees there is never a second row. The state is
  `Opportunities.ArchivedAt`/`ArchivedBy` — **never** `SecurityIdentity.IsActive`, which is the market's "currently active
  and tradable" value and is overwritten by the next provider fetch. `includeArchived=true` reads the archived rows; the
  detail route keeps resolving them. Archiving deletes nothing: the PostgreSQL documents stay, and the only erasure is
  `WI-0196` (purge), which is `PROPOSED`, administrator-only and unauthorized. The action is offered **only** to an
  account holding `Opportunity.Update`: an analyst sees **Read only** and a sentence naming the capability, never a button
  the server will refuse (`WI-0200`). `ArchivedBy` records that account's display name — the endpoint read
  `User.Identity.Name`, which resolved to `unknown` because the development token carries its name as `unique_name`, so
  the fix reads the canonical principal projection.
- **A tracked ticker can be refreshed on request** (`WI-0206`, `DEC-151`). The detail page offers **Refresh this ticker** to
  an account holding `Opportunity.Update`; the route resolves the configured providers by capability and hands each payload to
  the single ingestion path with `JobId = "refresh:{principal}"`, so the profile, 90 days of bars, the reported statement
  periods and the segments are written the way a scheduled run would write them, and the answer reports per-source counts.
  An unconfigured or refusing provider is a stated absence (`Not covered: …`), not a failed refresh; news is not per-symbol
  and is not claimed. The first probe logged `WI-0207` (no `SEC_USER_AGENT`, so no statement provider) and `WI-0208` (the
  Yahoo quote endpoint answers 401, so no market snapshot).
- **A thesis can be stated and moved from the workbench** (`WI-0201`, `WI-0202`, `DEC-150`). A principal holding
  `Thesis.Modify` edits the statement and its two scores, and the recorded available transitions become a select with a
  required reason; an account without the capability reads both and is told which capability they need. The save posts the
  whole document — the recorded assumptions, risks and catalysts travel through unchanged — and every change is recorded
  against the principal (`ThesisContentRevisions` for a save, the transition history for a move). The platform's refusals
  are shown as theirs: **409** for a forbidden move, **400** for an invalid one, **403** for the capability. Each recorded
  assumption carries an evidence control (status, confidence, evaluated date) and the expectation panel records a measure and
  value and, for an open row, its realised outcome; the governance state is re-read after every write and no band is derived
  in the browser (`WAVE-3.26`).
- **The diagnostics panel has an opt-in trace level** (`WI-0194`, `DEC-145`). Settings offers **Failures only** (the
  default), **Workflow** and **Verbose**; the choice is a per-browser display preference under **`piq-trace`**, read
  before the first trace and before the session restore, and applied to the one sink. Workflow records one `Info` entry
  per successful API call (method, path, status, elapsed ms); Verbose adds navigation and session-lifecycle lines.
  Failures are recorded at every level, the panel's counts stay issue counts, and an `Info` entry never evicts a failure.
  The route is a path, never a query value — the failure detail was narrowed from `PathAndQuery` at the same time.
- **The diagnostics group an action's calls** (`WI-0197`, `DEC-147`). `PiqDiagnostics.BeginActivity(label)` opens a scope;
  every entry recorded while it is open is stamped with it, and disposing the scope closes the activity with its label,
  call count, duration and issue count. The panel renders an action as one block — header `Archive SMOKE-ZZ · 3 calls ·
  124 ms · no issues`, its entries indented beneath — and everything recorded outside an action stays a single line. Only
  the actions that drive calls open a scope (`Archive`/`Restore` and `Track`); page loads, navigation and session lines do
  not. Grouping is presentation: the level's rules, the issue counters, the 200-entry bound and its eviction order are
  unchanged, the activity list holds 50, and a reload forgets every group.
- **An API entry shows its whole request line on its own row** (`DEC-149`, superseding `DEC-145` point 4 for this line and
  amending `DEC-147` point 5). The first line is the outcome — `answered 200 in 41 ms` — and the second is the whole
  request: `GET /api/opportunities?skip=0&take=50`, method, path and query keys and values, in `.piq-diagnostics-request`, a
  monospaced row spanning the entry's grid. A refusal carries the same line. No body, header or credential is traced: the
  application and bearer tokens are headers and never enter a URI. The query *is* now visible, by the lead's direction —
  bounded by where the sink lives (page memory, no telemetry, copied only when the reader presses Copy).
- **A group is copied on its own, or all of them** (`WI-0198`, `DEC-148`). Each group header carries a **Copy** that copies
  that action alone — its header line and its own entries, never a neighbour's — and the bar's **Copy all** copies the panel
  as shown: every block in order, each route on its own row, the detail included. `PiqDiagnosticsText` is the one owner of
  that text, so the panel and the clipboard cannot describe entries differently; the confirmation names what was copied
  (`Copied Archive SMOKE-ZZ.`) and a browser refusal is reported as a refusal. Nothing but the panel's own text is copied.
- **The top bar ends in a user menu** (`DEC-139`): one short word (`Analyst`), with the full name, the capability count
  and Sign out inside; Escape, an outside click and sign-out close it; signed out it is a Sign in link. **Settings live at
  the bottom of the drawer** (`DEC-135`) and are the **only** theme control (`DEC-136`). The agent-reasoning button is
  enabled only when an opportunity is selected (`DEC-140`). Host configuration is not editable in the browser, and the
  settings dialog says so.
- **Every bundle file is served, and a miss is a 404.** An extension the framework does not know (the ICU `.dat`) travels as `application/octet-stream`; a missing asset is a problem 404, never a 401 (`WAVE-3.6`). Static files are registered before routing, because a catch-all endpoint is selected during routing and static files defer to it.
- **A bundle that is absent is a named absence.** A host with no `wwwroot` says so at startup and answers a problem
  document at the first navigation (`DEC-090`); it never returns an empty 200 or an HTML page over `/api`.
- **The client's API address is rewritten at build time.** The staged bundle carries `{"PiqApi":{"BaseAddress":"/"}}`;
  the committed development file still names `http://localhost:5100/`, so `dotnet run` on 5002 is unchanged.
- **Secrets are environment variables from `.env`, never baked** (`DEC-120`). A missing value stops the group; the
  image's scan is part of the evidence.
- **The identity model in the hosted group is the development one** — mocked issuer, three development users,
  labelled non-production in the compose file, the runbook and the smoke output (`DEC-119`).
- **The smoke fixture is not data.** `SMOKE-ZZ` exists so a read returns a recorded row; its company name says what it
  is, and `down -v` deletes it.
- **A model output is an estimate with a stated error** (`DEC-111`). No field is a price target, a rating, a
  direction or a recommendation.
- **The split is by time and the leakage is designed out** (`DEC-113`). Every training row's forward window ends
  before the hold-out's first forward window begins; no shuffle and no random seed anywhere in the fit.
- **Too few recorded rows is a named absence** (`DEC-111`, `DEC-113`). Below 26 rows the route serves
  `isAssessable = false`, the counts and a reason. The production system of record holds **0 `TradeBars` rows**;
  `WI-0136` is the procurement that would change it.
- **The engine is the platform's own arithmetic** (`DEC-112`). `ML.NET` is declined (`WI-0149`).
- **The fitted artifact is fingerprinted, not re-derived** (`DEC-113`). No cross-machine bit-reproducibility is claimed.
- **Analogue discovery is a description of the record** (`DEC-114`). It is not a forecast and concludes no direction.
- **The MOIF weights are a versioned contract** (`DEC-115`). Every composite reports the version it used.
- **The calibration loop proposes and never applies** (`DEC-115`, `DEC-116`). No route applies a proposal; the suite
  asserts the stored scores are identical before and after the call.
- **A refusal is a result, not a lesson** (`DEC-116`). Below 8 recorded outcome pairs, below two measurable
  dimensions or below a 0.15 coefficient spread, the loop returns its counts and writes nothing.
- **The new routes have no screen** (`DEC-108`'s precedent). A statistical surface waits for `WI-0114`/`WI-0096`.
- **A backtest is a replay, not a forecast** (`DEC-103`), and **a signal never fills at its own session** (`DEC-105`).
- **The platform evaluates the history it holds** (`DEC-104`), bounded at 6 000 sessions, and **there is no
  portfolio** (`DEC-106`).
- **The risk reads require `Risk.Execute`** (`DEC-109`); the calibration route needs `Analytics.Execute` **and**
  `Thesis.Modify`. The hosted smoke test exercises both facts.
- **No options ingestion path exists** (`WI-0138`).
- **The bus is a transport, not a runtime.** Nothing starts it in the API, so `POST /api/agents/execute` is `501`
  with the true reason (`WI-0092`/`WI-0095`/`WI-0091`, `DEC-100`). The in-process path is the default; Development
  configures `rabbitmq`, which connects lazily.
- **Delivery is at-least-once** (`DEC-097`); a redelivery writes a second audit row with the same correlation.
- **The client has no data of its own** (`DEC-035`) and **the workbench cannot write** (`DEC-090`).
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` everywhere; no token in
  `localStorage`; a refresh signs you out by design. A deployed browser cannot hold the application token (`WI-0097`).
- **The integration host starts Hangfire** (`WI-0127`, `PROPOSED`) because `AddPiqScheduling` reads configuration at
  registration, before the test host's override is composed. A real defect, not a suite property.
- **The system of record was empty during the host checks.** The integration suite seeds and cleans its own data; the
  hosted store holds only the `SMOKE-ZZ` fixture between runs.
- **The group editor's picker is a search over the store** (`WI-0285`, `DEC-180`). The membership list is not the list page's
  loaded rows: a term is matched by the **read** (`OpportunityQueryFilter.Search`, on the symbol **or** the company name,
  case-insensitively, applied after the archive and visibility predicates), the matches are **bounded to twenty** with the
  count of what matched, and each row shows the ticker beside its expanded name. Typing is debounced 250 ms and a superseded
  read is cancelled, so a keystroke burst is one read. The group's own read carries its members' symbols and names
  (`TickerGroupView.Members`), which is what lets the *In this group* list show names and remove a member without searching
  for it; `MemberOpportunityIds` and `MemberCount` are projections of it, so nothing else changed shape. A reader without
  `Opportunity.Update` sees no picker at all and is told the capability it would need.
- **The four methods read one record, and a DCF answers with a measured grid** (`WI-0245`, `DEC-181`). `ValuationMethodInputs`
  carries the record's aggregates, the three authored scenarios, the set-level parameters and the set's **version and
  fingerprint**; a calculator is a pure function of it, so the same numbers come out of a unit fact and out of the real store.
  The discounted cash flow reports the projected flow, both present values, the enterprise value and the per-share value, or
  a **named absence** (no positive trailing free cash flow, no share count, a horizon outside 1–15, or a discount rate at or
  below the terminal growth). The sensitivity grid is nine cells per scenario, ±100 bp on the rate against ±50 bp on terminal
  growth, with a cell that falls to the terminal growth as an absence; the **base cell is the reported value**, and the four
  single-input moves are served as numbers — on the seeded record they are **+15.5% / −11.9%** and **+6.3% / −5.5%**, not the
  document's 20% to 30%, and the answer says what it measured rather than repeating the claim. The document's own
  simplification — enterprise value ÷ shares with **no net-debt bridge** — is named in every answer. Rounding happens once, at
  the boundary (four decimals), and the discount factors are a repeated decimal multiplication rather than a floating-point
  exponent.
- **The group editor is two tabs around one working group** (`WI-0286`, `DEC-182`). *Groups* answers which group — a name
  filter, the create field, a *Show retired* toggle, a listbox with each group's state and member count, and the lifecycle
  (Pause / Activate / Retire with its reason). *Members* answers which tickers — the store-wide picker on the left, bounded
  to **twenty** matches with the count of what matched and each row's symbol **and** company name, and the group's own
  membership on the right with a Remove per row, both panes scrolling. Membership is **staged**: tick and untick change a
  local selection, the footer says what is pending, **one Save** writes the whole list in one transaction
  (`PUT /api/ticker-groups/{id}/members` → `SetMembersAsync`), Discard restores the record, and switching group or creating
  one while dirty is refused rather than silently dropping the change. There is **no delete route**: a group is retired, never
  deleted, which is why the render gate reuses one `Render fixture` group instead of creating one per run (the two old
  timestamp groups are retired, and retired groups are behind a toggle).
- **One control style governs every field** (`WI-0287`). `.piq-input` — used by every text field, search box and filter — had
  no CSS rule and rendered as a browser-default rectangle; `.piq-field` carried two near-identical rules in two places. There
  is now **one** rule (surface-2, 1 px border, 8 px radius, 1.9 rem minimum height, the buttons' 0.85 rem font, a 120 ms
  transition, an accent border with a 3 px tinted focus ring, a muted placeholder and a disabled state), and a checkbox takes
  the accent colour globally. A new control uses `.piq-input`; a second definition of the same control is how the drift
  started, so there is deliberately no second definition.
- **The client's styling is one written standard** (`WI-0288`, `docs/architecture/PIQ-08-UI-Styling-Standard.md`). Before
  rendering a form, panel or window, read it: the four rules (one definition per control, tokens only, no inline styles,
  bounded lists), the 32-token table, the one control style and its states, the window and tab shells, the growable-list
  patterns, the five states every surface must have, the accessibility checklist, the render-gate assertions and the
  anti-patterns. `AGENTS.md` §10 points at it, and a style claim without a measurement in
  `tools/Invoke-ClientRenderCheck.ps1` is not evidence (`DEC-131`).
- **A local API run needs the Event Log provider filtered out** (see §2): sandbox constraint, not a product defect.
- **The valuation assumptions are authored, versioned and compute nothing yet** (`DEC-179`). A set records the analyst's own
  numbers — horizon, terminal growth, margin, preferred equity, intangibles, three method weights, three scenarios and the
  authored peers — with the author, the reason and the instant, and a replacement **supersedes** rather than edits: the old
  version stays readable for ever and `?version=N` serves it. "Current" is not a flag somebody sets; it is `SupersededAt`
  being null, enforced by a **filtered unique index**, so two current sets cannot exist even if a future caller tries. The
  **fingerprint names the content**, not the version (two versions with identical numbers share one), and an assessment
  will record the set id **and** its version so a value is always attributable. Nothing here prices anything: the four
  methods are `WAVE-4.4` and the composite is `WAVE-4.5`.
- **The peer cohort can be the analyst's, and the read says so** (`WI-0261`). When the current set names peers, the cohort
  read serves them — with each reference's source, date and caveat verbatim — and answers the tracked medians as *not
  read* with the reason, rather than as an empty fact. Medians are **one per metric**: a P/FFO cohort is never averaged with
  a P/E one. An explicit `?peers=` still overrides, because a query value is a question, not a record.
- **The spectrum is a weighted mean, and the count says how much of the view it used** (`WI-0248`, `WI-0249`, `DEC-184`).
  `ValuationSpectrumCalculator` combines the four methods per scenario: `Σ wₘ vₘ / Σ wₘ` over the methods that produced a
  value **and** carry a weight, with the **method count** and the **weighted share** beside it, so a two-method composite at
  0.6 of the weights cannot read as the whole opinion. The multiples enter **once** per scenario — P/E, else P/S, else
  EV/EBITDA, never averaged with one another — the weighted value is `Σ pₛ cₛ / Σ pₛ` with the probability mass it used, the
  dispersion is the **weighted** standard deviation about it, and the disagreement is the base case's method spread as an
  amount and a percentage with its count. The **liquidation floor is carried at weight zero and never enters the arithmetic**:
  it is in the table, so the exclusion is visible where the reader is. A weight set or a probability set that does not sum to
  one is **refused before any arithmetic** (`ValuationAssumptionRules.SumTolerance`, `0.0001`) because a set recorded before a
  rule changed still exists. The result is one **immutable** `ValuationAssessment` row naming the assumption set's **id and
  version** and the evidence fingerprint — which covers the set, the aggregates that entered and the cohort's medians, and
  deliberately **not** the last close, since a new session is not new evidence for the arithmetic. `POST
  …/valuation/assessment` (`Analytics.Execute`) recomputes and records a **new** row, refusing with 409 when no set is
  recorded or when the set was superseded mid-computation; `GET …/valuation` (`Opportunity.Read`) serves the latest or the
  named absence. It writes no score, no expectation, no thesis state and no recommendation.

## 5. Next Steps

**`WAVE-4.5` recorded the spectrum** (`WI-0248`, `WI-0249`, `DEC-184`). `WAVE-4.4` left four calculators that each answer a
question and cannot answer it together; this wave is the combination, and its acceptance test is **reproducibility** — PIQ 09
§9.1 records that the document's own exemplar does not reconcile, so every fact is a hand-computed example instead of the
exemplar's figures. The composite is a weighted mean over the methods that produced a value in that scenario, and it carries the
**count** and the **weighted share** so a two-method composite at 0.6 of the weights cannot read as the whole opinion; the
multiples enter **once** (P/E → P/S → EV/EBITDA) rather than being averaged with each other; the weighted value renormalises
openly when a scenario is absent; the dispersion is the **weighted** standard deviation about it; the disagreement is the base
case's method spread, as an amount and a percentage, with its count; and the **liquidation floor sits in the table at weight
zero**, outside every mean. A weight or probability set that does not sum to one is refused **before any arithmetic**, because a
set recorded before a rule changed still exists. The result is one immutable `ValuationAssessment` row naming the assumption
set's **id and version** and an evidence fingerprint that covers the set, the aggregates and the cohort's medians — and not the
last close, which enters no method's arithmetic. Live on the integration record the base case is **491.7153**
(0.4 × 900 + 0.4 × 316.5382 + 0.2 × 25.50) and the floor **200**. Evidence: **21 unit + 5 integration facts**, unit
**990 → 1011**, integration **229 → 234**, migration **14** on both stores (**54** tables), render **admin 21/147**, smoke
**14 claims**, seam **7**, image `piq/webapi:3.3.93`. The gate also found `WI-0289`: the refresh-budget facts read the real day
and asserted their own label appeared in a refusal that names only the three largest labels of that day — they now read a fixed
probe day. **The wave is `DONE`**; `WAVE-4.6` (the buy arithmetic and the staged plan) is next, with a recorded weighted value to
multiply.

**`WAVE-4.18-Refinement` gave the controls one style** (`WI-0287`). The lead's report was exact: the inputs were
"plain rectangles". `.piq-input`, the class every text field, search box and filter on the page carries, had **no CSS rule at
all** — the browser drew it — while the buttons beside it were fully styled and `.piq-field` had grown two near-identical rules
in two places, one on each surface token. Both are deleted and folded into **one** rule: `--piq-surface-2`, a 1 px
`--piq-border`, an 8 px radius, a 1.9 rem minimum height, padding, the buttons' 0.85 rem font, `border-box` and a 120 ms
transition, with `:hover` (`--piq-accent-strong`), `:focus` (accent border plus `0 0 0 3px var(--piq-accent-tint)`, no browser
outline), a muted placeholder, a disabled state, the native search decoration suppressed and a global checkbox accent. The
render gate now proves it numerically: `styled|same-height|8px` — solid border, 8 px radius, real padding, and a height within
4 px of the Save button in the same footer. Evidence: render **admin 21/147**, `analyst` 19/104, unit **973**, integration
**225**, image `piq/webapi:3.3.90`, no migration, no decision (a trivial fix inside an existing design).

**`WAVE-4.18` rebuilt the group editor** (`WI-0286`, `DEC-182`). It had grown by addition — a group list, a create field, a
lifecycle row, a picker and a member list stacked in one scroll — and two of its three defects were the gate's fault, not the
markup's: the `Render <timestamp>` groups came from a render run with no delete route to remove them, and the right-hand
member list rendered **every** member, so the wall of rows simply moved from the left pane to the right one. The editor is now
**two tabs around one working group**: *Groups* (a name filter, create, *Show retired*, a listbox with state and count, the
lifecycle row) and *Members* (the store-wide picker bounded to twenty matches with symbol **and** company name on the left, the
group's membership with Remove on the right, both scrolling). Membership is **staged** — the footer names *N to add · M to
remove*, **one Save** writes the whole list through the new `PUT /api/ticker-groups/{id}/members` in one transaction, Discard
restores, and switching group or creating one while dirty is refused with a note — which is what makes a two-pane selector
honest: the reader sees the delta before it is real. The tabs are `role="tablist"`/`tab`/`tabpanel` with `aria-selected`,
roving `tabindex` and Arrow/Home/End, and the layout (tab bar, split panes, footer, badges, hover/selected rows) is built from
the 28 existing tokens in `.piq-groups-*` — no package, no invented colour. The two junk groups are **retired** with a written
reason and hidden behind the toggle, and the gate now **reuses** one `Render fixture` group, clearing it on entry and leaving
it empty. Evidence: **3 integration facts** (one call reconciles both directions and is idempotent; a hidden row is refused 404
naming it; a retired group 409 and an unknown one 404), render **admin 21/146** (the group route went from 5 assertions to 11)
and **analyst 19/104**, integration **222 → 225**, image `piq/webapi:3.3.89`, no migration. The first gate run **failed**
(`not-picked`) because the harness clicked "the first match" instead of the fixture's row; the picker's rows now carry
`data-symbol` and the group is cleared first.

**`WAVE-4.4` started: the arithmetic exists** (`WI-0245`, `DEC-181`). The wave turns the authored parameters into values,
and its entry item — the discounted cash flow — is done. `ValuationMethodInputs` is the one record the four methods read
(the aggregates, the three authored scenarios, the set-level parameters, the set's version and fingerprint), so each
calculator is a pure function that can be checked by hand and that cannot quietly choose a parameter. The DCF projects
`FCF₀ × (1 + g)^t` with a **repeated decimal multiplication**, discounts a Gordon terminal value to today, divides by the
share count and rounds **once** at four decimals; its answer carries the projected flow, both present values, the enterprise
value and the per-share value — or a named absence. The **nine-cell grid** (±100 bp on the rate, ±50 bp on terminal growth)
gives a cell whose rate reaches the terminal growth an absence, keeps the base cell equal to the reported value, and serves
the four single-input moves as measurements: on the seeded record (free cash flow 200, derived shares 10, authored at 8%
growth, 10% discount, three years and 2.5% terminal growth) the value is **316.5382** per share and the moves are
**+15.5278% / −11.8716%** on the discount rate and **+6.2647% / −5.4816%** on terminal growth. The document claims 20% to 30%;
the platform reports what it measured and does not tune an input to reach the claim. The DCF's inherited simplification —
enterprise value ÷ shares, no net-debt bridge — is named in the answer rather than silently corrected. Evidence: **14 unit +
4 integration facts**, unit **959 → 973**, integration **218 → 222**, render unchanged at admin **21/140**, image
`piq/webapi:3.3.88`, no migration. **The wave is `IN PROGRESS`**: `WI-0246` (the multiples) and `WI-0247` (the dividend
discount and the asset floor) continue in `Session: Stage-4-Wave-4.4..4.4-Refinement`, the split the kickoff declared before the
wave opened.

**`WAVE-4.16-Refinement` made the group editor usable at a hundred tickers** (`WI-0285`, `DEC-180`). The lead's report was
exact: the membership list was one checkbox per row **the list page had loaded**, so it could not reach past the first fifty,
it repeated whatever group filter the toolbar had, and at a hundred rows it was a wall of symbols. The fix is a read, not a
layout: `GET /api/opportunities?search=` matches the ticker's symbol **or** its company name, case-insensitively, in the same
predicate the page and its total share and **after** the visibility rule — so a term can never surface a row the reader may
not see, and a term that matches nothing answers an empty page rather than the store. The picker is hand-written (`DEC-132`):
a debounced field, twenty bounded matches each with its expanded name, a count line that says how many matched, a checkbox to
include or exclude, and the group's own members listed with their names and a Remove action (from `TickerGroupView.Members`,
resolved in one query). Proved in the browser: the fixture was found by symbol, ticked into a throwaway group with its name
shown, then removed; an analyst sees no picker and the capability it needs. Evidence: **7 unit + 5 integration facts**, unit
**952 → 959**, integration **213 → 218**, render **admin 21/140** and **analyst 19/103**, image `piq/webapi:3.3.87`, no
migration. The first render run **failed** (`no-group`): a plain `@bind` listens to `change`, not `input`, so the field had
to dispatch both — and `[InlineData(null)]` was found to crash the in-process runner while reporting a failure.

**`WAVE-4.3` made the analyst's numbers a recorded, versioned set** (`WI-0243`, `WI-0244`, `WI-0261`, `DEC-179`). Stage 4's
blocker was never the arithmetic: it was that every growth rate, discount rate, terminal growth, peer multiple,
probability, margin, preferred-equity figure and intangible deduction is the analyst's, and the platform may not state one
of its own (`DEC-173` point 2). A set is now three tables — the set, its three scenarios and its authored peers — with the
version as an **ordinal that is never reused** and "current" **derived** from `SupersededAt` and enforced by a filtered
unique index, so a replacement supersedes and never edits and `?version=N` still serves what it replaced. The validator is a
pure function in `PIQ.Domain`, which is why the API, the service and the tests agree about what a valid set is: a blank is
refused **naming the parameter**, the probabilities and the weights must each sum to 1 inside one tolerance (`0.0001`,
shared with `MoifWeightSet`), `r` must be **strictly** above `g_term`, and the peer references must carry a source and a date
or they are refused. The cohort read now prefers the analyst's peers and **says which basis it used**, with one median per
metric so a P/FFO cohort is never averaged with a P/E one. Live on `AAPL`: v1 → v2 (**201**), v1 still readable, the sum
refused naming **1.100000**, a blank refused naming it, `r = g_term` refused naming both rates, analyst **403**, and the
authored cohort's P/E median **22.5** over n = 3. Evidence: **45 rules + 3 contract unit facts**, **6 integration facts**,
unit **904 → 952**, integration **207 → 213**, migration **13** on both stores (**53** tables), image
`piq/webapi:3.3.86`. The kickoff's "migration 13 today" was **one ahead** — both stores held 12 — and the record was
corrected rather than inherited.

**`WAVE-3.11` turned "the page renders" into a recorded observation.** The lead opened the UI session (`DEC-130`) with
three items and chose the package-free evidence route (`DEC-131`): `tools/Invoke-ClientRenderCheck.ps1` seeds a real
session, drives the installed Chrome over the DevTools protocol and holds **8 routes / 47 assertions** in each theme with
a PNG per route. It found `WI-0180` on its first run (the dashboard's attribution panel was bound to a string literal and
could never draw), proved `WI-0170` in both themes and in the toggle direction, and `DEC-132` closed the component-system
question (`DEC-061`).

**`WAVE-3.12` put the diagnostics panel in the page** (`DEC-133`, 2026-11-29), and **`WAVE-3.13` docked it** (`DEC-134`):
it is flush against the bottom edge of the main panel, full width, with the page scrolling above it, asserted
`docked|full|static` in both themes. The same conversation exposed `WI-0182` — **an analyst still cannot add an
opportunity**: no route, no screen, and the ingestion job only enriches rows that already exist.

**`WAVE-3.13` also gave the client its settings surface** (`DEC-135`): Settings at the bottom of the left drawer opens a
modal with Appearance (theme), Session (principal, capabilities, expiry, Sign out) and About (API origin, client version).
The only stored preference is still `piq-theme`; host configuration is not editable from the browser and the dialog says
so.

**`WAVE-3.14` made the panel findable and left one theme control** (`DEC-136`, `DEC-137`): the docked panel was measured
correct but a 38-pixel strip at the bottom edge reads as a status line, so the drawer carried **Diagnostics** above
Settings with a count badge, the bar said **Show** / **Hide**, and both drove one shared `PiqDiagnosticsView`; the top
bar's "Dark theme" button is gone, and the Settings modal is the only theme control (`DEC-127` amended).

**`WAVE-3.15` docked it on the right and reworked the bar** (`DEC-138`…`DEC-140`): a full-height right rail with the
drawer's Diagnostics entry withdrawn, a **user menu** at the far right with a one-word account and Sign out inside
(`DEC-139`), and the agent control disabled unless an opportunity is selected (`DEC-140`).

**`WAVE-3.16` fixed the dock to the browser window's edge** (`DEC-141`): the rail was at the right edge of the page
column, one layout box in from the window and below the banner, which is not what "far right of the browser window" means.
It is now `position: fixed; top: 0; right: 0; bottom: 0`, full height, with the shell reserving its width so the banner and
the page end at the rail — asserted `window-right|window-height|fixed`, with the user menu uncovered.

**`WAVE-3.17` moved it below the banner and gave it its title** (`DEC-142`): anchored in the workspace, so it starts at the
banner's bottom and runs to the window's bottom; the rail says **Diagnostics** only (the counts are a status line inside
the open panel) and keeps the dot clear of the border with padding — asserted
`window-right|below-banner|to-bottom|absolute` and the exact label.

**`WAVE-3.18` put it in the layout so it cannot cover anything** (`DEC-143`): the workspace is a row of drawer, page and
dock; the dock is `flex: 0 0 auto` with no `position`, `z-index` or offsets, so opening it reflows the page instead of
overlaying it — asserted `window-right|below-banner|to-bottom|static`, with the page ending left of the dock closed **and**
open.

**`WAVE-3.19` gave the client its one write: tracking a ticker** (`DEC-144`). `POST /api/opportunities`
(`Opportunity.Update`) resolves the symbol through the configured market-data provider and records it through the single
ingestion path with an empty identifier — the create-on-resolve mode — then reads the last 90 days of bars. The **Track a
new opportunity** form sits at the top of the opportunities page, and the screening workbench points at it. Against the
running host, `MSFT` was created with **63 recorded sessions** and the list reads Microsoft Corporation / Technology. The
actor is recorded in the ingestion job id; `DEC-090` is amended for this one write. The lead's request for a diagnostics
**trace level** is recorded as `WI-0194` with `DEC-145` drafted (Failures / Workflow / Verbose, `piq-trace`).

**`WAVE-3.20` built the diagnostics trace level** (`DEC-145`, accepted with its five open points settled). Settings has a
**Traceability** section with **Failures only** (the unchanged default), **Workflow** and **Verbose**; the choice is a
per-browser preference under `piq-trace`, read before the first trace and before the session restore. Workflow records one
`Info` entry per successful API call (method, path, status, elapsed ms); Verbose adds navigation and session-lifecycle
lines. Failures are recorded at every level, Info never counts as an issue or opens the panel, and an Info entry never
evicts a failure — it is dropped instead. The trace route names the `AbsolutePath`, never a query value. The render check
proves both levels on a fresh page load, and the image is `piq/webapi:3.3.19`.

**`WAVE-3.21` made Archive the platform's "remove"** (`DEC-146`, accepted with points 4 and 9 settled: re-onboarding an
archived symbol restores it, and a repeat call is a 200 that reports the state). The lead's request — *"I need to be able
to remove or archive a ticker (symbol)"* — is answered by **archive and restore**, not by deletion: `Opportunities` gains
`ArchivedAt`/`ArchivedBy` (the **9th** migration, two nullable columns, the schema stays **36** tables, `IsActive`
untouched), the list and its count exclude archived rows through one `Apply` filter with `includeArchived=true` to read
them back, and `POST /api/opportunities/{id}/archive` and `…/restore` answer 200 with the current state under
`Opportunity.Update`. Re-onboarding an archived symbol **restores** it with the same identifier and no provider call, and
`TrackedOpportunities.Tracked()` stops the market-data, end-of-day, news and memory-maintenance jobs seeing it. The client
gains the row action with a named confirmation, an **Archive state** tag and a **Show archived** filter, and no new storage
key. Evidence: **17 unit + 7 integration facts**, render **13 routes / 80 assertions** per theme as `pm` (11 / 69 as
`analyst`, the two archive routes skipped by name), smoke **14 claims**, image `piq/webapi:3.3.20`.

**`WAVE-3.22` grouped an action's calls and moved the route to its own row** (`DEC-147`). The lead read the Workflow trace
and asked for exactly that: *"when tracing a request like archiving a group should be created for this particular group of
tasks instead of just listing a bunch of calls"*, and the request URL *"should be in a line below"*. A user action now
opens an **activity** — `PiqDiagnostics.BeginActivity("Archive PIQX")`, disposed by `using` — every entry recorded while it
is open is stamped with it, and the panel renders the action as one block whose header names it, counts the calls, gives
the elapsed time and says whether anything failed; a refusal still closes its group and marks it. `Archive <symbol>`,
`Restore <symbol>` and `Track <symbol>` are the scopes; page loads, navigation and session lines stay single lines. Each API
entry's first line is now `POST answered 200 in 41 ms` and its route (`/api/opportunities/{id}/archive`, still
`AbsolutePath` only) sits on its own monospaced grid row, because a route with an identifier was several times the line's
width. Grouping is presentational: levels, the issue counters, the 200-entry bound and its eviction order are unchanged.
Evidence: **6 activity + 5 contract unit facts**, render **13 routes / 86 assertions** per theme as `pm` (11 / 69 as
`analyst`), smoke **14 claims**, image `piq/webapi:3.3.21`.

**`WAVE-3.23` shows the whole request line** (`DEC-149`). The lead asked for the line below an API entry to be "the whole
`GET ... + URI`", with the query's keys and values. The first line is now only the outcome (`answered 200 in 41 ms`) and the
second is the request as sent — `GET /api/opportunities?skip=0&take=50` — in the panel and in the copied text; a refusal
carries it too. This supersedes `DEC-145` point 4's path-only rule **for that line**: the query is visible because the
reader is investigating the call, and the exposure is bounded by the sink (page memory, no telemetry, nothing leaves the
browser). No body, header or credential is traced — the tokens are headers. Evidence: render `request-separate` and
`below|1|-1|method` with the request line asserted, **748 unit + 165 integration**, smoke **14 claims**, image
`piq/webapi:3.3.23`.

**`WAVE-3.22` was refined the same day: copying a group, or all of them** (`DEC-148`, `WI-0198`). The lead asked that
"each group can be copied individually or all of them". `PiqDiagnosticsText` is now the one owner of every string the panel
pastes — one entry (message line, route on its own row, detail), one group (its header and **only** its own entries), the
whole document in the order shown — and the panel's grouping and header words moved into it, so the clipboard cannot drift
from what is on screen. The bar's button reads **Copy all**; each group header has a **Copy** that reports
`Copied Archive SMOKE-ZZ.` or the browser's refusal. Evidence: **6 text + 1 contract facts**, render **13 routes / 89
assertions** per theme as `pm` (11 / 69 as `analyst`), smoke **14 claims**, image `piq/webapi:3.3.22`.

**`WAVE-3.27` was refined: the host names its data sources, and every connector reaches the router** (`WI-0209`). The read
`GET /api/connectors` and a **Data sources** section in Settings now say which sources this host can use and whether each is
configured, so a missing kind of fact has a visible reason. Building it exposed a composition defect: `AddPiqConnectors`
registered `IConnectorProvider` with `TryAdd`, which keeps only the first registration — the router saw **Yahoo alone**, and
the SEC, FRED, Finnhub and the RSS feed could never be resolved, whatever the configuration said. Every connector now
registers with `AddSingleton`. A controlled probe (a synthetic `SEC_USER_AGENT`, no SEC request made) flipped the SEC to
*configured* and removing it flipped back. Evidence: **1 registration + 3 unit + 2 integration facts**, render **15 routes /
104 assertions** as `pm` and **14 / 81** as `analyst`, smoke **14 claims**, image `piq/webapi:3.3.29`. Setting your real
`SEC_USER_AGENT` is now the only step between the store and reported financials.

**`WAVE-3.27` fills a ticker's record on request** (`WI-0206`, `DEC-151`). The hosted group runs no scheduler and onboarding
reads only the identity and the bars, so the store held no reported periods for any ticker. The detail page now offers
**Refresh this ticker**; the route asks the configured providers and hands each payload to the single ingestion path with
`JobId = "refresh:{principal}"`, then reports what each source wrote and what it could not ask. The first probe (MSFT)
answered **200** with one profile row and five bar rows, and refused the rest honestly: the Yahoo v7 quote endpoint returns
**401**, and no financial-statement provider is configured because `.env` carries no `SEC_USER_AGENT` — compose now forwards
the key. Those two are logged `PROPOSED` as `WI-0207` and `WI-0208`. Evidence: **3 unit + 3 integration facts**, render
**15 routes / 101 assertions** as `pm` and **14 / 78** as `analyst`, smoke **14 claims**, image `piq/webapi:3.3.28`.

**`WAVE-3.26` finishes the thesis authoring path** (`WI-0203` … `WI-0205`, `DEC-150`). Each recorded assumption now carries an
evidence control — status, confidence and the evaluation date the platform requires — and the expectation panel records a
measure and value, then the realised outcome for the rows still `Open`; the platform recomputes the variance, the status and
any health assessment, and the client derives none of them. Host probe: the fixture assumption went `Unverified/55 →
Challenged/35`, `Revenue/100` was recorded `Open`, and `105` resolved it `Exceeded` with a variance of 5; an analyst is
refused **403** on both routes. Evidence: **6 unit facts**, render **14 routes / 100 assertions** as `pm` and **13 / 77** as
`analyst`, smoke **14 claims**, image `piq/webapi:3.3.27`. With that, `WI-0112` — the thesis write path — is delivered in four
increments: statement, lifecycle, evidence, expectations.

**`WAVE-3.25` makes the thesis lifecycle a control** (`WI-0202`, `DEC-150`). The recorded available transitions are a select
with the reason the platform requires; the move is recorded against the account and the history reads back *who, when, from,
to and why*; and the platform's refusals arrive as theirs — **409** for a forbidden move, **400** for one its own rule
rejects (validating a thesis with no assumption), **403** for an account without `Thesis.Modify`. Host probe: `pm` moved the
fixture `Created → Validated` — **200**, history `Created -> Validated by Development Portfolio Manager: Every recorded
assumption carries evidence.`; the analyst's move answered **403**. Evidence: **4 unit facts**, render **14 routes / 95
assertions** as `pm` and **13 / 75** as `analyst`, smoke **14 claims**, image `piq/webapi:3.3.26`.

**`WAVE-3.24` makes a thesis authorable** (`DEC-150`, `WI-0201`). The three theses ingestion created had empty statements and
no path to change them; the workbench now offers `pm`/`admin` a form for the statement and its two scores, saving through
`POST /api/thesis`, which records a content revision against that account — the probe left one row, actor *Development
Portfolio Manager*. The recorded assumptions, risks and catalysts travel through unchanged, because the route replaces the
document. An analyst reads the thesis and is told which capability authoring needs; the analyst save is **403**. The
lifecycle, evidence and expectation surfaces were split into `WAVE-3.25` (authorized by the same decision). Evidence:
**5 unit facts**, render **14 routes / 92 assertions** as `pm` and **13 / 73** as `analyst`, smoke **14 claims**, image
`piq/webapi:3.3.25`.

**`WAVE-3.21` was refined: the archive action is gated, and the actor is recorded** (`WI-0200`). The lead reported that
archiving "keeps showing up". It was not the archive: the route answered **403** for an `analyst`, who was still shown the
button, so every click was refused and the row stayed. The page now asks its own session
(`Session.Credentials.Can(PiqClientCapabilities.OpportunityUpdate)`) and renders Archive/Restore only inside that check,
with **Read only** and the capability named in its place; the endpoint attributes the archive through
`http.User.ToSecurityPrincipal().Name`, so `ArchivedBy` reads **Development Portfolio Manager** instead of `unknown` — the
same hole had made every onboarding provenance `onboarding:unknown`. Host probe: archive → `Archived` /
`Development Portfolio Manager`, default list `totalCount 0`, restore → `Restored`. Evidence: **751 unit + 165
integration**, analyst render **12 routes / 71 assertions** with the new `opportunities-read-only` route, pm render
**13 / 89**, smoke **14 claims**, image `piq/webapi:3.3.24`.

**The other half of the "remove" request is still open.** **`WI-0196`** (purge — administrator, irreversible, destroys the
audit trail) stays `PROPOSED`; it is **two waves**, destructive, needs its own Level-1 decision (proposed `DEC-149`, seed
`docs/handoff/Wave-3-36-Kickoff.md`) and depends on `WI-0072`'s cross-store consistency. `WI-0112` (the thesis write path)
remains the recommended non-destructive alternative.

**`WI-0207` and `WI-0210` are delivered (2026-12-05).** `SEC_USER_AGENT` is set to the operator's own contact identity from this
machine's git config (`Eduardo Sobrino esobrino@openk.com`) in the untracked `.env`, so `/api/connectors` reports `sec-edgar`
configured. Three defects fell out of the first real calls and are all fixed: no automatic decompression (the SEC answers gzip),
a change tracker that leaked entities between the statements and segments payloads, and a period mapping that keyed rows by
(end, fiscal year, quarter) while the identity is the end date — producing two rows with one key. **The store now holds 77
reported periods for MSFT** (FY2026 revenue 331 839 000 000, EPS 17.95), the API serves them with a year-over-year comparison,
and a second refresh writes no duplicate.

**Working preference (lead, 2026-12-05):** every answer about what comes next names a **recommendation** with its reason,
not only a list of options — and a session close always ends with the suggested next step.

**The programme is closed.** Stages 1–3 are delivered, `WAVE-3.5` closed the record on 2026-11-26, and **37 work items
remain `PROPOSED`** — registered in `docs/handoff/Programme-Close.md` §3 under six themes, each with the trigger that
would make it worth doing. Nothing is scheduled, so a next session needs a **Level-1 decision** recorded as its own
`DEC-` entry, exactly as `DEC-125` opened `WAVE-3.4`, `DEC-130` opened `WAVE-3.11`, `DEC-133` opened `WAVE-3.12`,
`DEC-134`/`DEC-135` opened `WAVE-3.13`, `DEC-136`/`DEC-137` opened `WAVE-3.14`, `DEC-138`…`DEC-140` opened `WAVE-3.15`,
`DEC-141` opened `WAVE-3.16`, `DEC-142` opened `WAVE-3.17`, `DEC-143` opened `WAVE-3.18`, `DEC-144` opened `WAVE-3.19`,
`DEC-145` opened `WAVE-3.20`, `DEC-146` opened `WAVE-3.21`, `DEC-147` opened `WAVE-3.22` and `DEC-126` closed the programme.

`docs/handoff/Programme-Close.md` §5 names the three tracks in the order this programme would take them — deployability
and browser identity (`WI-0158`, `WI-0097`), real data (`WI-0136`, `WI-0071`, `WI-0072`), the agent runtime (`WI-0092`,
`WI-0095`, `WI-0091`, `DEC-046`). `Post-Stage-3-Decision.md` remains as the earlier options note. Neither grants
anything.

| Session | Waves | State |
| :--- | :--- | :--- |
| `Stage-3-Wave-3.20` | UI — the diagnostics trace level (`WI-0194`) | **`DONE`** — `DEC-145`; seed `docs/handoff/Wave-3-20-Kickoff.md`; closure `docs/handoff/Wave-3-20.md` |
| `Stage-3-Wave-3.21` | UI — archive and restore a tracked ticker (`WI-0195`) | **`DONE`** — `DEC-146`; seed `docs/handoff/Wave-3-21-Kickoff.md`; closure `docs/handoff/Wave-3-21.md`; one migration (the 9th), image `piq/webapi:3.3.20` |
| `Stage-3-Wave-3.22` | UI — the diagnostics group and the route row (`WI-0197`) | **`DONE`** — `DEC-147`; closure `docs/handoff/Wave-3-22.md`; client only, image `piq/webapi:3.3.21` |
| `Stage-3-Wave-3.22-Refinement` | UI — copy a group, or all of them (`WI-0198`) | **`DONE`** — `DEC-148`; record `docs/handoff/Wave-3-22-Refinement.md`; client only, image `piq/webapi:3.3.22` |
| `Stage-3-Wave-3.23` | UI — the whole request line (`WI-0199`) | **`DONE`** — `DEC-149`; closure `docs/handoff/Wave-3-23.md`; client only, image `piq/webapi:3.3.23` |
| `Stage-3-Wave-3.21-Refinement` | UI — the archive gate and the actor (`WI-0200`) | **`DONE`** — `DEC-146` executed; record `docs/handoff/Wave-3-21-Refinement.md`; client + endpoint, image `piq/webapi:3.3.24` |
| `Stage-3-Wave-3.24` | UI — a thesis you can state (`WI-0201`) | **`DONE`** — `DEC-150`; closure `docs/handoff/Wave-3-24.md`; client + page, image `piq/webapi:3.3.25` |
| `Stage-3-Wave-3.25` | UI — the thesis lifecycle as a control (`WI-0202`) | **`DONE`** — `DEC-150`; closure `docs/handoff/Wave-3-25.md`; client + page, image `piq/webapi:3.3.26` |
| `Stage-3-Wave-3.26` | UI — the rest of the thesis document (`WI-0203` … `WI-0205`) | **`DONE`** — `DEC-150`; closure `docs/handoff/Wave-3-26.md`; client + page, image `piq/webapi:3.3.27` |
| `Stage-3-Wave-3.55` | Data — the schedule should not pay for what cannot be filled (`WI-0238`) | **`DONE`** — `DEC-172`; closure `docs/handoff/Wave-3-55.md`; exclusions + the archive, image `piq/webapi:3.3.76` |
| `Stage-3-Wave-3.54` | Data/UI — the tier-aware fill schedule (`WI-0237`) | **`DONE`** — `DEC-171`; closure `docs/handoff/Wave-3-54.md`; budget allocated across tickers, image `piq/webapi:3.3.74` |
| `Stage-3-Wave-3.53` | UI — the plan before the button (`WI-0236`) | **`DONE`** — `DEC-170`; closure `docs/handoff/Wave-3-53.md`; plan visible before the act, image `piq/webapi:3.3.73` |
| `Stage-3-Wave-3.52` | Data/UI — smart fill: plan inside the tier (`WI-0235`) | **`DONE`** — `DEC-169`; closure `docs/handoff/Wave-3-52.md`; plan-first fill, image `piq/webapi:3.3.71` |
| `Stage-3-Wave-3.51` | Data/UI — fill the record, then assess (`WI-0233`, `WI-0234`) | **`DONE`** — `DEC-168`; closure `docs/handoff/Wave-3-51.md`; one fill action and the assessment the radar reports, image `piq/webapi:3.3.68` |
| `Stage-3-Wave-3.50` | Data/UI — the filing subject and the market answer (`WI-0231`, `WI-0232`) | **`DONE`** — `DEC-167`; closure `docs/handoff/Wave-3-50.md`; re-capture, items, SEC link and the reaction line, image `piq/webapi:3.3.66` |
| `Stage-3-Wave-3.49` | UI — an entry a reader can use (`WI-0230`) | **`DONE`** — `DEC-166`; closure `docs/handoff/Wave-3-49.md`; filings state what they mean, image `piq/webapi:3.3.64` |
| `Stage-3-Wave-3.48` | UI — the measure that capped the table (`WI-0229`) | **`DONE`** — long-table pages use the whole main column, record `docs/handoff/Wave-3-48.md`, image `piq/webapi:3.3.63` |
| `Stage-3-Wave-3.47` | UI — every panel in the chain (`WI-0228`) | **`DONE`** — long tables stretch the inner and outer panels, record `docs/handoff/Wave-3-47.md`, image `piq/webapi:3.3.61` |
| `Stage-3-Wave-3.46` | UI — the table that outgrew its panel (`WI-0227`) | **`DONE`** — long tables take the panel's full width, record `docs/handoff/Wave-3.46.md`, image `piq/webapi:3.3.60` |
| `Stage-3-Wave-3.45` | UI — the panel that could not open again (`WI-0226`) | **`DONE`** — record `docs/handoff/Wave-3-45.md`; the control survives a collapse, image `piq/webapi:3.3.58` |
| `Stage-3-Wave-3.44` | Platform — which bundle is this tab running (`WI-0225`) | **`DONE`** — build marker + versioned stylesheet, record `docs/handoff/Wave-3-44.md`, image `piq/webapi:3.3.57` |
| `Stage-3-Wave-3.43` | Platform — the fix that reached the browser (`WI-0224`) | **`DONE`** — no-cache on the bundle, record `docs/handoff/Wave-3-43.md`, image `piq/webapi:3.3.56` |
| `Stage-3-Wave-3.42` | UI — the collapse control and the tables (`WI-0222`, `WI-0223`) | **`DONE`** — `DEC-163` amended; closure `docs/handoff/Wave-3-42.md`; icon placement + shared table styling, image `piq/webapi:3.3.55` |
| `Stage-3-Wave-3.41` | Data — the administrator's catalog (`WI-0221`) | **`DONE`** — `DEC-165`; closure `docs/handoff/Wave-3-41.md`; cross-opportunity list + single-artifact delete, image `piq/webapi:3.3.54` |
| `Stage-3-Wave-3.40` | Data — the catalog viewer (`WI-0220`) | **`DONE`** — `DEC-164`; closure `docs/handoff/Wave-3-40.md`; list + preview + download, image `piq/webapi:3.3.52` |
| `Stage-3-Wave-3.39` | UI — every panel collapses (`WI-0219`) | **`DONE`** — `DEC-163`; closure `docs/handoff/Wave-3-39.md`; one behaviour for every zone and panel, image `piq/webapi:3.3.50` |
| `Stage-3-Wave-3.37-Refinement` | UI — the erasure act is an icon that expands (`WI-0218`) | **`DONE`** — record `docs/handoff/Wave-3-37-Refinement.md`; image `piq/webapi:3.3.49` |
| `Stage-3-Wave-3.38` | Platform — a complete erasure (`WI-0072`) | **`DONE`** — `DEC-162`; closure `docs/handoff/Wave-3-38.md`; memory purge, image `piq/webapi:3.3.48` |
| `Stage-3-Wave-3.37` | Platform — purge a tracked ticker (`WI-0196`) | **`DONE`** — `DEC-153`; closure `docs/handoff/Wave-3-37.md`; route + panel, image `piq/webapi:3.3.47` |
| `Stage-3-Wave-3.36` | Platform — measuring the guard, `WI-0217` closed (`DEC-161`) | **`DONE`** — closure `docs/handoff/Wave-3-36.md`; transaction-scoped lock, image `piq/webapi:3.3.45` |
| `Stage-3-Wave-3.35` | Platform — a guard the probe can see (`WI-0217`) | **`IN PROGRESS`** — `DEC-160`; record `docs/handoff/Wave-3-35.md`; lock + guard delivered, end-to-end unproven, image `piq/webapi:3.3.43` |
| `Stage-3-Wave-3.34` | Platform — proving the scale claim (`WI-0216`, `WI-0217`) | **`DONE`** — `DEC-159`; closure `docs/handoff/Wave-3-34.md`; **claim falsified**, `WI-0217` `PROPOSED`, image `piq/webapi:3.3.41` |
| `Stage-3-Wave-3.33` | Data — the news job fans out per ticker (`WI-0215`) | **`DONE`** — `DEC-157` follow-on; closure `docs/handoff/Wave-3-33.md`; job + marker interface, image `piq/webapi:3.3.40` |
| `Stage-3-Wave-3.32` | Data — company news per ticker (`WI-0214`) | **`DONE`** — `DEC-157`; closure `docs/handoff/Wave-3-32.md`; refresh + page, image `piq/webapi:3.3.39` |
| `Stage-3-Wave-3.31` | Platform — the scheduled refresh follows the tier cadence (`WI-0213`) | **`DONE`** — `DEC-156`; closure `docs/handoff/Wave-3-31.md`; scheduler job, image `piq/webapi:3.3.38` |
| `Stage-3-Wave-3.30` | Platform — one scheduler across replicas (`WI-0160`) | **`DONE`** — `DEC-155`; closure `docs/handoff/Wave-3-30.md`; guarded entry points, image `piq/webapi:3.3.37` |
| `Stage-3-Wave-3.29` | Data — the refresh budget follows the subscription (`WI-0212`) | **`DONE`** — `DEC-154`; closure `docs/handoff/Wave-3-29.md`; API + Settings, image `piq/webapi:3.3.36` |
| `Stage-3-Wave-3.28` | Data — bulk history through the provider already held (`WI-0136`) | **`DONE`** — `DEC-152`; closure `docs/handoff/Wave-3-28.md`; API + page, image `piq/webapi:3.3.35` |
| `Stage-3-Wave-3.27-Refinement` | Data — the host names its data sources (`WI-0209`) | **`DONE`** — `DEC-151` executed; record `docs/handoff/Wave-3-27-Refinement.md`; API + Settings, image `piq/webapi:3.3.29` |
| `Stage-3-Wave-3.27` | Data — a tracked ticker can be refreshed (`WI-0206`) | **`DONE`** — `DEC-151`; closure `docs/handoff/Wave-3-27.md`; API + page, image `piq/webapi:3.3.28` |
| `Stage-4-Wave-4.3` | Valuations — the authored, versioned assumption set and the authored peer cohort (`WI-0243`, `WI-0244`, `WI-0261`) | **`DONE`** — `DEC-179`; closure `docs/handoff/Wave-4-3.md`; migration **13** on both stores, image `piq/webapi:3.3.86` |
| `Stage-4-Wave-4.16-Refinement` | UI — the membership picker searches the store and shows each ticker's name (`WI-0285`) | **`DONE`** — `DEC-180`; record `docs/handoff/Wave-4-16-Refinement.md`; client + API, image `piq/webapi:3.3.87` |
| `Stage-4-Wave-4.4..4.4` | Valuation — the discounted cash flow and its measured grid (`WI-0245`) | **`DONE`** — `DEC-181`; wave continued at `WI-0246`/`WI-0247` in the refinement session; image `piq/webapi:3.3.88` |
| `Stage-4-Wave-4.4..4.4-Refinement` | Valuation — the multiples, the dividend discount and the floor (`WI-0246`, `WI-0247`) | **`DONE`** — `DEC-183`; closure `docs/handoff/Wave-4-4.md`; image `piq/webapi:3.3.92` |
| `Stage-4-Wave-4.5` | Valuation — the spectrum and the recorded assessment (`WI-0248`, `WI-0249`, + `WI-0289`) | **`DONE`** — `DEC-184`; closure `docs/handoff/Wave-4-5.md`; seed `docs/handoff/Wave-4-6-Kickoff.md`; migration **14** on both stores, image `piq/webapi:3.3.93` |
| `Stage-4-Wave-4.18` | UI — the group editor rebuilt: two tabs, a bounded picker, one Save (`WI-0286`) | **`DONE`** — `DEC-182`; record `docs/handoff/Wave-4-18.md`; client + one route, image `piq/webapi:3.3.89` |
| next session (not defined) | purge a tracked ticker (`WI-0196`, `PROPOSED`) | **`DEFERRED`** — destructive, awaiting `DEC-153`; seed `docs/handoff/Wave-3-36-Kickoff.md` |

Carry-over candidates, unchanged and still `PROPOSED` (none in this session's scope): `WI-0158` (the cloud arm),
`WI-0160` (one scheduler across replicas), `WI-0149` (the
`ML.NET` package), `WI-0150` (a durable applied-weights record), `WI-0136` (bulk historical EOD ingestion), `WI-0137`
(a portfolio/position model), `WI-0138` (an options ingestion path), `WI-0139` (a risk surface), `WI-0112` (the thesis
write path), `WI-0113` (a catalog read), `WI-0115` (the memory narrative), `WI-0109`, `WI-0110`, `WI-0111`, `WI-0106`,
`WI-0104`, `WI-0103`, `WI-0101`, `WI-0097`, `WI-0091`–`WI-0095`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`,
`WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and `WI-0041`–`WI-0043`.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The image is a **local tag**; no registry holds it | It cannot be deployed from another machine, and no registry digest exists | `DEC-121` states it; a push needs credentials and `AGENTS.md` §4 — `WI-0158` |
| The hosted store uses `sa` from `.env` | A fixture credential, not a production one; the store is disposable | `DEC-118`; `down -v` destroys it; managed identity on Azure SQL is `WI-0158` |
| The hosted group runs the **development identity model** | No real tenant, no managed identity; it must never be read as production | `DEC-119`; the compose file, runbook and smoke output all say non-production |
| The image build depends on the sibling `Edam` checkout | A machine without `..\Edam` cannot build the image (nor the solution) | `DEC-121`; the dependency predates this wave; vendoring or a submodule is a separate decision |
| One replica, scheduler disabled | A scaled deployment would need `WI-0160`, and a single replica has no failover | The group is a check, not a deployment; `DEC-118` |
| The base image is pinned but not hardened or CVE-scanned | A base-image vulnerability is invisible to this wave's evidence | The exact tag and digest are recorded; scanning is `WI-0158` |
| `WI-0097` still open | A deployed browser cannot hold the application token | Unchanged by this wave; the development session record is not a production mechanism (`DEC-128`) |
| The API is the only host of the client (`DEC-124`) | A CDN or a separate static host would need its own decision and origin boundary | The served bundle is same-origin; `DEC-083` still forbids a CDN |
| The hosted group borrows the development search, catalog and broker | The check cannot start without the development group, and its data sits in the development index and catalog | Named at startup (`WI-0166`) and in `PIQ-04` §8.7; self-containment has a written trigger (`DEC-125`) |
| The render gate needs an installed browser (`DEC-131`) | A machine or CI host without Chrome cannot make a visual claim | Exit **2** names the absence; the host provisions a browser; `DEC-131` records the trade rather than hiding it |
| The npm registry is unreachable from this workstation | A package-based harness (Playwright) cannot be installed here | `DEC-131` chose Node built-ins and the installed browser; adopting Playwright later is its own decision |
| The render fixture lives in the disposable store | A fresh store answers the empty state and the chart routes cannot be proved | `tools/Seed-RenderFixture.ps1`; the check fails loudly with the instruction when the store is empty |
| The trace level is a **browser preference**, not telemetry | Another browser, another origin or a cleared profile starts quiet; there is no server-side record of it | `DEC-145`; the level is display-only and the sink remains page-scoped, like `DEC-129`'s |
| Information can be dropped when the sink is full of issues | A page holding 200 failures records no workflow lines | `DEC-145` point 5; an Info entry never evicts a failure, and failures are always recorded |
| The trace names a path, never a query value | A query's search phrase or identifier cannot be reconstructed from the trace | `DEC-145` point 4; deliberate, and the failure detail was narrowed to `AbsolutePath` at the same time |
| **Archive keeps everything, including the search documents** | "Remove" does not erase: a reader who needs the record gone must not be told archive did it | `DEC-146` point 1 and 7; erasure is `WI-0196` (purge), destructive, administrator-only and unauthorized |
| **No archive history** | `ArchivedAt`/`ArchivedBy` describe the current state; who archived what, when, more than once, is not recorded | `DEC-146` point 2; a lifecycle audit table would be its own migration and decision |
| **The archive routes need `pm`/`admin`** | An `analyst` sees the Archive control and gets a 403; the render check must run as `pm` to prove the hidden row and the restore | `DEC-146` point 3; the render tool names the skip for the analyst instead of asserting a refusal, and the fixture is repaired before and after the run |
| **A diagnostics group is presentation, not retention** | An evicted entry does not rewrite its group's header, and a reload forgets every group | `DEC-147` point 4; the counts are what the sink recorded, and the sink stays page-scoped (`DEC-129`) |
| **Only three actions are grouped** | A page load's reads are still single lines; a reader may expect a "detail load" group | `DEC-147` point 3; an action that deserves a group adds one call site, through the one scope API |
| A chart is recreated on a theme change (`WI-0170`) | Interaction state inside the library figure (zoom, hover) does not survive the repaint | The figure is redrawn from the same recorded payload; the alternative (a library update path) did not repaint |
| The system of record holds **no recorded bars** | The risk model answers a named absence in production | `WI-0136` (`DEC-104`, `DEC-113`) |
| `ML.NET` is declined but the title names it (`WI-0149`) | A later reader may read the decline as an omission | `DEC-112` records the trade |
| A weight proposal is recorded but cannot be applied (`WI-0150`) | The loop informs a human; it cannot change the contract | `DEC-115`; the stored record is `WI-0150` |
| The calibration loop's sample is a fixture | The production store holds no outcome pairs, so the loop refuses | `DEC-116`; the refusal carries its counts |
| The analogue search reads one opportunity's own record | A cross-opportunity question is unanswered | `DEC-114` |
| The MassTransit 8.5.7 package decision awaits human ratification (`AGENTS.md` §4) | A licensing-impact package is in the build before a signature | `DEC-096` records version, licence, delivery and disposal |
| Delivery is at-least-once, not exactly-once | A redelivery beyond the 4 096-entry window runs a turn twice | `DEC-097` |
| Nothing pumps the bus in the host (`WI-0092`) | The bus runs no turn until a pump is driven | `DEC-100`; the route stays `501` with the true reason |
| A real model cannot be called (`DEC-046` open) | Agent explanations remain the stub's placeholder | The seam, bus, pump, guardrail and audit row are complete |
| The integration host still starts Hangfire (`WI-0127`) | Slower hosts, shared-DB job writes | Logged `PROPOSED` |
| The hand-written arm is the standard (`DEC-132`) | Every screen is hand-written, by decision | The component set and the 28 tokens; a component system needs its own Level-1 decision |
| `dotnet test` cannot start the VSTest host here | VSTest aborts before a test runs | `tools/Run-PiqTests.ps1` (`DEC-050`); build Debug first |
| The default `dotnet build` uses named-pipe helpers the sandbox can deny | `MSB3883` or "Build FAILED … 0 Error(s)" | `--disable-build-servers -m:1 -nodeReuse:false` |
| The API cannot start with the default logging stack here | `Win32Exception (5)` before the host listens | Filter the Event Log provider (§2) |
| The vendored Mermaid engine is 5 537 838 B raw | The diagram page downloads ~1.13 MB before it draws | `DEC-083`, lazy; `WI-0111` |
| The Plotly wrapper assembly is 5 082 393 B | Every analyst downloads ~0.85 MB compressed | `WI-0106` |
| CORS allow-list is configuration | A new client origin fails as a browser network error | Logged at startup; `ClientCorsTests` pin allow/deny |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

**`WAVE-4.5` logged one item and delivered it: `WI-0289`.** The wave's first integration gate run came back **233 passed, 1
failed** — `RefreshBudgetBasisTests.ARefusalNamesWhatConsumedTheDayAndLeavesTheHarnessOut`, which asserted that a refusal names
**its own** billable label. The refusal names only the **three largest** labels of the day's window, and the test read the
**real** day in the shared store; on 2026-12-14 that store held three labels with more runs than the test's two, so the
assertion failed for a reason no code had. The failure is not new — any day whose store carries three busier labels would
produce it, and this wave's own repeated suite runs are what surfaced it. Both facts now take a `ProbeTimeProvider` fixed at
`2031-03-04T12:00Z`, seed their rows at it and read the window it defines: **2 passed** in isolation and **234 / 0** in the
suite. No `src/` change; recorded as a delivered item rather than a note because a red gate blocks a wave's closure. The
lesson joins `WAVE-4.18`'s: **a test that mutates or measures shared state must own its window or its fixture.**

**`WAVE-4.4`'s entry item logged one question and this wave answered it.** The DCF recorded that a composite might one day face a
**negative** method value (a multiples or floor value can be negative; a DCF's cannot, because a non-positive base is an
absence). `DEC-184` settled it by not special-casing it: the composite is a mean over the methods that produced a value, and a
negative value is a value — the arithmetic is the analyst's, and suppressing a method because its answer is inconvenient would be
the platform choosing (`DEC-111`). The floor, which is where a negative value is most plausible, is outside the composite anyway.

**`WAVE-4.18` logged no new work item**, and it repaired a defect of the gate's own making: the *"repeated groups"* the lead
saw were two `Render <timestamp>` groups the render check created on **every** run to prove the membership round trip, with no
delete route to remove them (a group can only be retired). They are now retired with a written reason, hidden behind the
editor's *Show retired* toggle, and the gate reuses one group named `Render fixture` — clearing it on entry and leaving it
empty. The general lesson is recorded rather than filed: **a gate that mutates shared state must own exactly one fixture and
leave it clean**, and a store that offers no delete route makes that mandatory rather than tidy. `Banks 78092` (two tickers)
remains from the earlier group probes and is one click from retirement.

**`WAVE-4.4`'s entry item logged no new work item**: the DCF found no platform defect and needed no new storage. It did
record a **finding about the source document**, which is recorded as a measurement rather than a defect: PIQ 09 §3.1 claims
that a ±1% move in the discount rate or a ±0.5% move in terminal growth changes the value "by 20% to 30%", and on the seeded
input set the platform measured **+15.5% / −11.9%** and **+6.3% / −5.5%**. That is not an error in the document — it is a claim
about one input set — and the answer says so (`DEC-181`, validation § `WAVE-4.4`). One question is left open for `WAVE-4.5`:
whether the composite should exclude a method value that is not positive (a negative DCF cannot arise from a non-positive
base, which is an absence, but a multiples or floor value can be negative); that is the composite's rule to settle, not this
calculator's.

**`WAVE-4.16-Refinement` logged no new work item**; it found two tool-level defects while proving the fix. **A plain `@bind`
listens to `change`, not `input`**, so the render script's first run set the *New group name* field, dispatched `input`, and
watched the Create button stay disabled — the verdict was `no-group`, not a mystery. **`[InlineData(null)]` breaks the
in-process runner**: xunit binds a lone `null` to the `params object[]` itself, so the row arrives as a null array and
`tools/piq-test-runner` throws a `NullReferenceException` while *reporting* the failure (`Program.cs:108`) instead of naming
it; the test was rewritten as its own fact. The runner is a tool, not a suite (`DEC-050`), so this is recorded rather than
repaired. The admin render run also leaves one empty `Render <timestamp>` group per run in the disposable hosted store — the
round trip needs a group it can fill and empty without touching an analyst's.

**`WAVE-4.3` logged no new work item**, and it repaired five documentation defects rather than absorbing work: nine wave
sections in §6 of the backlog (`WAVE-4.5`…`WAVE-4.12`, `WAVE-4.14`) had inherited `WAVE-4.17`'s "`DONE`" status line from a
scripted replace; the session-plan row carried a literal `` `n `` and two rows in one; the kickoff's migration count was
**one ahead** of both stores (12, not 13); §6 still opened with "*Nothing here is in progress … no code, schema or route
exists*" while seven of its waves were closed; and `WAVE-4.16`'s master-table cell still read `PROPOSED` although its own
section, its history row and the render evidence record it closed. All five are corrected in place with the correction
stated, and the history row for `Stage-4-Wave-4.17` is left as written: it names `WI-0284` as next because the row was
written before that item closed in the same session, and the closure is in the validation index (`## WI-0284`) — a row is
append-only, so it is noted here rather than rewritten. `DEC-178`, which `WAVE-4.17` used but never wrote into the
decisions log, is recorded there from the wave's own closure.

`WAVE-3.12` logged **one** discovery and absorbed none of it: **`WI-0182`** — an analyst cannot add an opportunity to
investigate. There is no route and no screen, and the ingestion job reads the symbols of *existing* opportunities and
enriches them — it never creates one, so today the only new row is the fixture a tool wrote in SQL. It is a write path,
a capability, an audit row and a `DEC-090` amendment: a decision. **It was closed by `WI-0193` in `WAVE-3.19`** (`DEC-144`).

`WAVE-3.11` logged and absorbed **`WI-0180`** (the dashboard's attribution panel bound to a string literal — found by the
first render-check run and fixed).

`WAVE-3.20` logged **no** new item: the trace level was already `WI-0194`, and it is now `DONE`.

`WAVE-3.21` logged **no** new item either: archive/restore was already `WI-0195` and is now `DONE`, and the one discovery it
made — that the two archive routes need a `pm` session, because an `analyst` holds no `Opportunity.Update` — is a property
of the capability model, recorded in the render tool rather than logged as work. **`WI-0196`** (purge) remains `PROPOSED`
with a proposed `DEC-149` recorded only in the seed `docs/handoff/Wave-3-36-Kickoff.md`; it is not authorized. **37 items
remain `PROPOSED`**; `docs/backlog/backlog-index.md` is the index of record and `docs/handoff/Programme-Close.md` §3 groups
them by theme, each with the trigger that would make it worth doing.

Deferred, not scheduled: a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request (`WI-0068`),
the agent runtime (`DEC-046`), and the rest of the presentation stack (MudBlazor, Tailwind, bUnit — closed by
`DEC-132`).












