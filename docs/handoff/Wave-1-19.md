# Wave Handoff Record · `WAVE-1.19` — Mermaid: the recorded thesis map

**Session**: `Stage-1-Wave-1.19` · **Date**: 2026-11-26 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.19` · wave range `WAVE-1.19` · item range `WI-0039`
**Successor**: `docs/handoff/Wave-1-20-Kickoff.md` (`WAVE-1.20`, analyst workbenches 1–4, entry item `WI-0040`)

## Scope

One item, one package, one amendment. `WI-0039` asks for Mermaid-rendered living-thesis trees and event flowcharts; the
wave delivered a **recorded thesis map** — the assumptions grouped by their recorded validation status, and the event flow
the platform's own columns record — because that is what the domain can support. The hard question was not the package; it
was **what the item is allowed to draw**, and `DEC-073` had already recorded while planning this wave that the honest
scope was a status-grouped graph and a one-hop flow.

**Change tier: Standard**, with the package decision `WAVE-1.18` deferred to this wave. No migration, no schema change, no
new route, no secret. Six decisions were recorded **before the first edit** (`DEC-083` … `DEC-088`).

## What changed

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0039` | Mermaid: living thesis trees and event flow | `DONE` (amended: a status grouping, not a dependency tree) |

- **Package (`DEC-083`).** Mermaid **12.3.0** (MIT) vendored at `wwwroot/js/vendor/mermaid.min.js` (**5 537 838 B**,
  SHA-256 recorded in the decision) with its licence beside it, loaded **lazily** from this application's own origin by
  `wwwroot/js/piq-mermaid.js` (**9 213 B**, four exports). No CDN, no shell `<script>` tag, no bUnit.
- **Payload builders (`PIQ.Client.Shared/PiqDiagramPayloads.cs`, new).** `PiqThesisDiagram` groups recorded assumptions by
  recorded `ValidationStatus` in the platform vocabulary's order and emits **only** root→group grouping edges;
  `PiqEventFlowDiagram` emits only the two edges a recorded column backs (`TriggerEventId`, `ImpactedAssumptionIdsJson`);
  `PiqMermaidText` holds the label escaper, the four tone class names and the two accessible descriptions. Both diagrams
  compose Mermaid source in C# and are covered by **17 unit facts**.
- **Component (`Components/PiqMermaidDiagram.razor`, new).** Renders the source through the module, offers zoom in/out/reset,
  replaces a failed diagram with a sentence naming the reason plus the caller's recorded fallback list, redraws when the
  read behind it changes, and releases the handle, the SVG and the module on teardown (`DEC-071`, `DEC-088`).
- **Page (`Pages/ThesisMap.razor`, new, `/thesis-map/{id}`).** Both diagrams at full width, with their captions built from
  the counts they contain and their named absences (`DEC-087`). Linked from zone 2 and the dashboard header; the nav
  drawer's stale note corrected.
- **Interop (`wwwroot/js/piq-mermaid.js`, new).** The lazy same-origin engine load, `securityLevel: 'strict'` with
  `htmlLabels: true`, wheel/pointer zoom and pan whose listeners are all removed on dispose, and an idempotent
  `dispose`. **7 interop-contract facts** pin the surface.
- **Styles (`wwwroot/css/app.css`).** The diagram canvas and zoom toolbar.
- **Tests.** 17 payload facts + 7 interop-contract facts = **24 new unit facts**; no integration fact, because no route
  was added.

## Validation

`docs/validation/validation-index.md` § `WAVE-1.19`. Numbers, not adjectives:

| Check | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit | **475 passed / 0 failed** (451 at open + 24 new facts) |
| Integration | **121 passed / 0 failed** (unchanged: no route added) |
| Session seam | **7 checks passed, exit 0** |
| Publish (`wwwroot`, `.br`/`.gz` included) | **232 files / 45 840 825 B (43.72 MB)** — was 225 / 37 402 706 |
| Secret scan | **232 files**, 9 `.env` values, **0 hits** |
| Schema | **47 tables**, no migration added; `__EFMigrationsHistory` **8** rows |
| Host facts | engine **200 · 5 537 838 B**; module **200 · 9 213 B**; `/thesis-map/{id}` **200** |
| Grammar | both generated sources parsed by the vendored engine's own parser: **`flowchart-v2`, parse OK** |

## Decisions recorded

`DEC-083` … `DEC-088` — all in `docs/handoff/decisions-log.md`, all taken at the session open, before the first edit:

- **`DEC-083`** Mermaid 12.3.0 (MIT) vendored, lazily loaded from this origin behind one interop module, full distribution.
- **`DEC-084`** The "tree" is the recorded status grouping, labelled as a grouping; no dependency edge is drawn.
- **`DEC-085`** Node colour is the recorded confidence through `PiqScoreScale`; an unassessed assumption is Unknown, not red.
- **`DEC-086`** The flow draws the two recorded edges and names the event→expectation leg no row records.
- **`DEC-087`** Both diagrams live on a dedicated page; zone 2 keeps its table and gains a link.
- **`DEC-088`** Render evidence stays build + unit + contract + host facts; "disposed" is node, listeners and handle gone.

## Discoveries logged, not absorbed

- **`WI-0109`** (`PROPOSED`, **P2**) — the assumption dependency the map cannot draw: a recorded parent/child column (or
  edge table), a migration and a **Significant**-tier decision. The item's title is amended until then.
- **`WI-0110`** (`PROPOSED`) — the event→expectation link: no row records it, so the diagram draws two legs and names the
  third. Either record the link or record that the platform does not model it.
- **`WI-0111`** (`PROPOSED`) — the vendored engine is 5.28 MB (**1.13 MB** brotli) for two diagram types; a trimmed build
  is the recorded route to a smaller one.

No other discovery was absorbed and no scope was widened. `WAVE-1.20`'s entry item is `WI-0040`; `WI-0039`'s dependency
tree and the event→expectation edge are now named items rather than implied promises.

## Next

`WAVE-1.20` — analyst workbenches 1–4 (`WI-0040`, `WI-0044`). Seed: `docs/handoff/Wave-1-20-Kickoff.md`. The order is
`DEC-073`'s; the component-system approval (`DEC-061`'s open question) is that wave's day-one decision.
