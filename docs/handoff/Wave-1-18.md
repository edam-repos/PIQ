# Wave Handoff Record · `WAVE-1.18` — Charting Stack (ApexCharts, TradingView, Plotly)

**Session**: `Stage-1-Wave-1.18` · **Date**: 2026-11-26 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.18` · wave range `WAVE-1.18` · item range `WI-0037`, `WI-0038`
**Successor**: `docs/handoff/Wave-1-19-Kickoff.md` (`WAVE-1.19`, entry item `WI-0039`)

## Scope

The wave existed to answer a procurement question, and it answered it before writing a component — five decisions, in
writing, at the open:

- **ApexCharts for Blazor 8.0.0** (MIT; ApexCharts.js 8.8.1 core, premium modules unused, no key, no watermark) draws the
  recorded return-attribution breakdown, with its engine served from the application's own origin (`DEC-068`).
- **TradingView Lightweight Charts 5.3.0** (Apache-2.0) is *vendored* into `wwwroot` with its licence beside it and driven by
  one hand-written module — there is no NuGet wrapper for a JavaScript library, and a CDN would be a second origin boundary
  (`DEC-069`).
- **No moving average is drawn** (`DEC-070`). `WI-0037`'s title lists one; a moving average is a number the platform never
  recorded, and averaging recorded closes in the browser is the arithmetic `DEC-035` forbids. The recorded series is
  `WI-0102`.
- **One handle, one owner, released once** (`DEC-071`): the disposal contract `WAVE-1.20`'s workbenches inherit, including the
  failure path that falls back to the recorded SVG panel rather than an empty box.
- **Plotly.Blazor 7.2.0** (MIT; plotly.js 3.7.0) is approved, and `WI-0038` was **amended to build the read it needed**
  (`DEC-072`): `OptionContracts` were recorded but no route served them — the same situation `WI-0099` fixed for `TradeBars`
  in `WAVE-1.17`. Two of the four surfaces ship from recorded columns; two are deferred with their read named rather than
  fabricated (`WI-0103` correlation, `WI-0104` simulation).

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0037` | Dual charting stack and `PiqPriceChart` | `DONE` |
| `WI-0038` | Plotly risk surfaces (and the option-chain read) | `DONE` |

## What changed

- **The price chart (`WI-0037`).** `Components/PiqPriceChart.razor` replaces `PiqRecordedBarSeries` as zone 3's panel: latest
  recorded close and session, one candle per recorded session and a volume strip through
  `wwwroot/js/piq-price-chart.js`, the recorded return attribution beside it
  (`Components/PiqReturnAttribution.razor`), and the older SVG panel kept as the failure fallback. `PiqCandleSeries` and
  `PiqAttributionBreakdown` are pure functions in the package-free `PIQ.Client.Shared`, so the payloads are unit-tested
  without a browser.
- **The risk surfaces (`WI-0038`).** `GET /api/opportunities/{id}/option-chain` — `IOptionChainRepository` /
  `OptionChainRepository` over the existing table, `OptionChainService` with its empty-chain note, `OptionChainEndpoints`,
  `Opportunity.Read`; no migration, no write path. `Components/PiqRiskSurfaces.razor` plots a volatility surface and a Greeks
  heatmap with Plotly, plus the recorded expectation bands, with `PiqSurfaceGrid` owning the placement (gap, collision,
  recorded axes). `Pages/RiskSurfaces.razor` (`/surfaces/{id}`) binds the chain and the expectation state; the dashboard
  links to it.
- **The client's read surface.** `PiqApiClient` gained `GetAttributionAsync` and `GetOptionChainAsync`; `RecordedAttribution`,
  `PerformanceAttributionState`, `RecordedOptionContract` and `OpportunityOptionChain` join `PIQ.Client.Shared`, all reading
  the API's dialect (names for enums, `null` for an absence).
- **The shell and styling.** `index.html` loads the vendored library from its own origin; `Program.cs` registers the chart
  service; `wwwroot/css/app.css` gains the candle, attribution and surface canvases (19 022 → 20 046 bytes).
- **Platform.** Three registrations and one endpoint mapping (`Program.cs`), two new domain/application types, no schema
  change, no secret.

## Decisions recorded

`DEC-068` ApexCharts 8.0.0 (MIT, self-hosted) · `DEC-069` Lightweight Charts 5.3.0 (Apache-2.0, vendored, one interop
module) · `DEC-070` no moving average, `WI-0102` for the recorded series · `DEC-071` one handle, one owner, released once ·
`DEC-072` Plotly.Blazor 7.2.0 (MIT), the option-chain read, and the two deferred surfaces.

## Validation

- `dotnet build PIQ.slnx -c Release` → **0 warnings, 0 errors**.
- Unit suite → **429 passed / 0 failed / 0 skipped** (409 at the wave's open; +20 facts).
- Integration suite → **119 passed / 0 failed / 0 skipped** (115 at the wave's open; +4 facts).
- Served over HTTP: `/` **200**, `/dashboard/{id}` **200**, `/surfaces/{id}` **200**, `css/app.css` **200** (20 046 B),
  `appsettings.json` **200**, the vendored library **200** (198 600 B), `js/piq-price-chart.js` **200** (4 086 B),
  `_content/Blazor-ApexCharts/js/blazor-apexcharts.js` **200**, `_content/Plotly.Blazor/plotly-3.7.0.min.js` **200**.
- Secret scan: **381** published files searched for each of the **9** non-trivial `.env` values → **0 hits**.
- Schema: SQL Server unchanged (**47 tables / 7 migrations**); PostgreSQL unchanged. This wave adds no migration.
- `pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.

Claim-by-claim evidence is in `docs/validation/validation-index.md` § `WAVE-1.18`, including the limits: no browser
instrument (`WI-0096`), so "the chart renders" is build + unit + host facts; and the option chain has no ingestion path yet,
so a real chain renders the platform's empty-chain note.

## Discoveries logged, not absorbed

- `WI-0102` — the platform records no moving-average series, so the chart draws none (`DEC-070`).
- `WI-0103` — a correlation matrix needs a correlation the *platform* computes and records over many opportunities' bars.
- `WI-0104` — a scenario distribution needs a simulation the platform does not run; the recorded bands are plotted instead.
- `WI-0105` — the chart packages publish every build and locale they ship (10 primary files / 7.27 MB), not only the ones the
  client loads.

`WI-0096` stays `PROPOSED`: no component-test package was approved, so the rendering limit is unchanged.

## Next

`Session: Stage-1-Wave-1.19` — wave range `WAVE-1.19` · item range `WI-0039` · next item `WI-0039`
(`PROPOSED` → set `READY` on open). The seed is `docs/handoff/Wave-1-19-Kickoff.md`. Its day-one decision is the Mermaid
package, and the wave draws recorded thesis health rather than judging it.
