# Wave Handoff Record · `WAVE-1.17` — Primary Dashboard Six Zones

**Session**: `Stage-1-Wave-1.17` · **Date**: 2026-11-22 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.17` · wave range `WAVE-1.17` · item range `WI-0036`, `WI-0099`
**Successor**: `docs/handoff/Wave-1-18-Kickoff.md` (`WAVE-1.18`, entry item `WI-0037`)

## Scope

`WI-0036` arrived as one item describing six zones, two of which were blocked on routes that did not exist and two of which
looked like they needed a charting library. The session's first act was therefore not a component but five decisions
(`DEC-063` … `DEC-067`), taken with the human lead before any markup existed:

- **No package.** Zones 3 and 4 are hand-written SVG over recorded values. A radar is geometry over recorded sub-scores,
  and a price panel is geometry over recorded bars; neither needed ApexCharts or TradingView, and `DEC-061`'s precedent —
  an item's title naming a library is not an authorisation — still held (`DEC-063`).
- **Zone 3's data was built here.** `WI-0099` is inside the wave: the bars route is a read over an existing table with an
  existing index, it unblocks Zone 3 now and `WAVE-1.18`'s candlesticks later (`DEC-064`).
- **Zone 6 was not.** A turn route over the in-process sink would answer `[]` forever and lose every row on restart; the
  item was re-scoped onto the durable sink and the runner it actually needs (`DEC-065`).
- **Render evidence stayed honest.** No component-test package; the geometry moved into `PIQ.Client.Shared` so it could be
  proven, and the rendering limit was recorded rather than papered over (`DEC-066`).
- **Two reads moved to the platform's side of the wire.** The notification route gained an opportunity filter and the
  scorecard its recorded dimension count, so the client neither filters nor counts (`DEC-067`).

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0036` | Primary opportunity intelligence & expectation governance dashboard | `DONE` |
| `WI-0099` | Expose the recorded bar series the quote panel must draw | `DONE` |

## What changed

- **The dashboard (`WI-0036`).** `Pages/Dashboard.razor` at `/dashboard/{opportunityId:guid}`, six zone sections over nine
  recorded reads, reachable from an opportunity row and from the detail page. Each zone loads, fails and reports absence on
  its own: one unreachable surface cannot blank the other five.
- **Zone 3's route (`WI-0099`).** `GET /api/opportunities/{opportunityId}/bars?take=` — the most recent sessions, oldest
  first, with the total recorded beside the page; an empty series carries the platform's note; `404` for an unknown
  opportunity; `Opportunity.Read`. `IOpportunityBarRepository` / `OpportunityBarService` / `BarSeriesEndpoints`. No
  migration, no write path.
- **Two additive read surfaces (`DEC-067`).** `GET /api/notifications?opportunityId=` filters in the store;
  `OpportunityScorecardModel.AvailableDimensionCount` and `OpportunityMetricsModel.AvailableDimensionCount` carry the
  platform's own count instead of leaving the client to tally flags.
- **The client's presentation core.** `PIQ.Client.Shared` gained the recorded-thesis, metric, expectation, event and bar
  contracts; `PiqRadarGeometry` and `PiqSeriesGeometry` (pure, unit-tested); `PiqTimeline` (deterministic merge of the three
  event surfaces); `PiqDimensionLabels`; and `PiqAgentDrawerState`, so a page can ask the shell for the agent panel without a
  static or a JS round trip. `PiqApiClient` gained eight read methods.
- **The components.** `PiqDimensionRadar` (SVG radar, gaps for unscored dimensions), `PiqRecordedBarSeries` (price line and
  volume strip over recorded bars), `PiqEventTimeline` (three sources, newest first). The shell's drawer is now driven by
  `PiqAgentDrawerState`; the nav drawer names what is actually live.
- **Styling.** The zone grid, radar, price/volume canvases, band cards and timeline in `wwwroot/css/app.css` (13 310 →
  19 022 bytes), single-column under 900 px.
- **Platform.** `MapPiqBarSeriesEndpoints` wired in `Program.cs`; two repository/service registrations; no package, no
  migration, no schema change, no secret.

## Decisions recorded

`DEC-063` hand-written SVG, charting stack still unapproved · `DEC-064` the recorded-bars route and "latest recorded close,
not a live quote" · `DEC-065` Zone 6 keeps its empty state and `WI-0095` is re-scoped · `DEC-066` render evidence is build +
unit + host facts · `DEC-067` the notification filter and the recorded dimension count.

## Validation

- `dotnet build PIQ.slnx -c Release` → **0 warnings, 0 errors**.
- Unit suite → **409 passed / 0 failed / 0 skipped** (375 at the wave's open; +34 facts).
- Integration suite → **115 passed / 0 failed / 0 skipped** (109 at the wave's open; +6 facts).
- `pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.
- Client served over HTTP: `/` **200**, `/dashboard/{id}` **200** (deep link), `/opportunities/{id}` **200**,
  `/components` **200**, `css/app.css` **200** (19 022 bytes), `appsettings.json` **200**,
  `_framework/PIQ.Client.Shared.wasm` **200**.
- Secret scan: **428** bundle files searched for each of the nine non-trivial `.env` values → **0 hits**.
- Schema: SQL Server unchanged (**47 tables / 7 migrations**); PostgreSQL unchanged. This wave adds no migration.

Claim-by-claim evidence is in `docs/validation/validation-index.md` § `WAVE-1.17`, including the honest limit: there is no
browser instrument in the session, so "the six zones render" rests on the build, the geometry facts and the host facts, not
on a rendered page (`WI-0096`).

## Discoveries logged, not absorbed

- `WI-0100` — `PiqSessionState.SelectOpportunity` publishes on every call, so `OpportunityDetail.razor` — which selects what
  it loaded while subscribed to `Changed` — issues an unbounded sequence of reads. Found while wiring Zone 6 (which selects
  only when the drawer is opened); not fixed here.
- `WI-0101` — the client bundle publishes the canonical domain assembly (`PIQ.Domain.*.wasm`, 326 933 bytes / 117 297
  gzipped, plus an 83 900-byte `.pdb`) so two enums can travel as names.

`WI-0095` was **amended**, not built: its description now names the durable turn sink and the runner as prerequisites.
`WI-0096` stays `PROPOSED`: no component-test package was approved, so the rendering limit is unchanged.

## Next

`Session: Stage-1-Wave-1.18` — wave range `WAVE-1.18` · item range `WI-0037`, `WI-0038` · next item `WI-0037`
(`PROPOSED` → set `READY` on open). The seed is `docs/handoff/Wave-1-18-Kickoff.md`. Its first act is the package decision
the item's title assumes: ApexCharts for Blazor, TradingView Lightweight Charts and Plotly, with versions, licences and the
JS-interop disposal contract. The dashboard and the bars route it reads are now live, so `WAVE-1.18` can replace PIQ's own
SVG behind the same recorded inputs instead of inventing a data source.
