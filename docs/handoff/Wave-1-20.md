# Wave Handoff Record · `WAVE-1.20` — The four analyst workbenches

**Session**: `Stage-1-Wave-1.20` · **Date**: 2026-11-26 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.20` · wave range `WAVE-1.20` · item range `WI-0040`, `WI-0044`
**Successor**: none in Stage 1 — `WAVE-1.20` is the last wave of `DEC-073`'s delivery order. Stage 2 (`WAVE-2.1–2.4`) is
`DEFERRED`; the resume point is `docs/handoff/current-handoff.md` §5 and the carry-over list there.

## Scope

Two items, grouped into one session on purpose (the grouping reason is in the backlog's `Wave 1.20` section, decided at the
open and not at the end): `WI-0040` and `WI-0044` are the same act — composing the shell, the Category B components and the
approved charts into four analyst screens — and splitting them would have opened two sessions that both began by reading the
same three waves' output.

The wave's hard questions were not rendering questions. They were **what a workbench is allowed to be**: whether a component
system is approved (it is not, `DEC-089`), whether the editor writes (it does not, `DEC-090`), whether the scenario panel is
authored or recorded (recorded, `DEC-092`), how many reads a screening grid may issue (one page, plus one scorecard on demand,
`DEC-093`), and what to do about a read the platform does not serve (draw the absence, `WI-0113`).

**Change tier: Standard.** Four Razor pages, four pure projections, two client read methods over routes that already existed,
one stylesheet block and one nav-drawer correction. **No package, no migration, no new route, no secret.** Six decisions were
recorded before the first edit (`DEC-089` … `DEC-094`).

## What changed

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0040` | Workbench 1 — living thesis & expectation workbench | `DONE` (amended: read-only, `DEC-090`; scenario panel is the recorded assessment, `DEC-092`) |
| `WI-0044` | Workbenches 2–4 — explorer, risk and memory | `DONE` (amended: a hand-written grid, `DEC-089`; one recorded page plus one on-demand scorecard, `DEC-093`; the catalogue viewer is a named absence, `DEC-094`) |

- **Projections, package-free (`PIQ.Client.Shared`, three new files).**
  `PiqWorkbenchPayloads.cs` holds `PiqAssumptionBoard` (one meter per recorded assumption, status counts in the platform
  vocabulary's order, unassessed count), `PiqExpectationPanel` (a scenario only when the platform recorded an assessable
  assessment with all three bands), `PiqOptionChainTable` (the recorded contracts in the route's order, with counts and the
  platform's empty note) and `PiqRiskInventory` (how many of the three recorded domains hold rows).
  `PiqScreeningPayloads.cs` holds `PiqScreeningRow` and `PiqScreeningGrid` (text filter over four recorded text columns, five
  orderings over recorded columns, deterministic tie-break). `PiqMemoryPayloads.cs` holds the two memory contracts,
  `PiqMemoryHit` and `PiqMemorySearch` (the `<mark>` stripper, the one-pass entity decoder and the source/kind labels).
- **Client reads (`PiqApiClient`, two methods).** `SearchMemoryAsync(query, take, opportunityId, kind)` and
  `GetMemoryRecordAsync(id)` bind routes that already existed; the client now carries 14 read methods.
- **Pages (`Pages/`, four new).** `/workbench/thesis/{id}` (five sections: the recorded thesis, the assumption meters, the
  recorded scenario, the event timeline, the agent drawer), `/workbench/screening` (the recorded page, the filter/sort, the
  on-demand scorecard), `/workbench/risk/{id}` (the three domains, the recorded chain, the recorded bands, the named
  absences) and `/workbench/memory` (the search form, the ranked hits, the record's metadata, the catalogue absence).
- **Wiring.** The nav drawer carries the two opportunity-independent workbenches and a note that is true again; the dashboard,
  the opportunities list, the thesis map and the risk-surfaces page link to the workbenches their data feeds.
- **Styles (`wwwroot/css/app.css`).** The meter family, the select/field family and the selected-row mark. No colour is chosen
  there: every tone class comes from `PiqScoreScale`.
- **Tests.** `PiqWorkbenchPayloadTests` (**27** cases), `PiqExplorerPayloadTests` (**24**) and three new
  `PiqApiClientTests` facts = **54 new unit facts**; no integration fact, because no route was added.

## Validation

`docs/validation/validation-index.md` § `WAVE-1.20`. Numbers, not adjectives:

| Check | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit | **529 passed / 0 failed** (475 at open + 54 new facts) |
| Integration | **121 passed / 0 failed** (unchanged: no route added) |
| Session seam | **7 checks passed, exit 0** |
| Publish (`wwwroot`, `.br`/`.gz` included) | **232 files / 46 052 732 B (43.92 MB)** — was 232 / 45 840 825; the file count is unchanged because no package was added |
| Secret scan | **232 files**, 9 `.env` values, **0 hits** |
| Schema | **47 tables**, no migration added; `__EFMigrationsHistory` **8** rows |
| Host facts | four workbench deep links **200**; `/css/app.css` **200 · 23 221 B** with the new classes served; the shell still has no Mermaid `<script>` tag; `/api/memory/search` **200** with 10 ranked hits; `/api/memory/records/{id}` **200** with metadata and no narrative field |

## Decisions recorded

`DEC-089` … `DEC-094` — all in `docs/handoff/decisions-log.md`, all taken at the session open, before the first edit:

- **`DEC-089`** No component system: the four workbenches are hand-written over the Category B set, and the grid is a
  projection and a `<table>`. A later procurement is `WI-0114`.
- **`DEC-090`** The workbench is read-only this wave; "editor" assembles recorded facts, and the write path is `WI-0112`.
- **`DEC-091`** Render evidence stays build + unit + host facts; no bUnit, `WI-0096` unchanged.
- **`DEC-092`** The bull/base/bear panel is the recorded assessment: nothing is authored and no band is derived.
- **`DEC-093`** The grid reads one recorded page and exactly one live scorecard on demand; no fan-out, no invented column.
- **`DEC-094`** The memory search binds the existing route; the snippet is projected to text, never markup; the catalogue
  viewer is a named absence and a logged read (`WI-0113`).

## Discoveries logged, not absorbed

- **`WI-0112`** (`PROPOSED`, **P2**) — the thesis-authoring write path: a route, a capability, an audit row and the deployed
  client's credential story. Until it lands, `WI-0040`'s wording says "monitor and challenge".
- **`WI-0113`** (`PROPOSED`, **P2**) — a catalog read for the browser client: no route serves `Edam.Data.Catalog` documents,
  so the catalogue viewer draws the absence.
- **`WI-0114`** (`PROPOSED`, **P3**) — the component-system procurement decision `DEC-061` left open, still open on purpose:
  MudBlazor (or an equivalent) with version, licence, delivery and disposal, when a wave actually needs one.
- **`WI-0115`** (`PROPOSED`, **P3**) — the memory record's narrative is written down and indexed but no read serves it: the
  record route carries metadata and fingerprints only.

No other discovery was absorbed and no scope was widened. The `WAVE-1.19` carry-overs (`WI-0109`, `WI-0110`, `WI-0111`) are
untouched and still `PROPOSED`.

## Next

`WAVE-1.20` closes **Stage 1**. There is no successor wave in `DEC-073`'s delivery order and no kickoff brief is written for a
wave nobody has authorized: **Stage 2 (`WAVE-2.1–2.4`) is `DEFERRED`** and opening it is a Level-1 decision, not a session's.

**Update, later the same day (2026-11-26).** That Level-1 decision has since been taken: `DEC-095` authorized Stage 2, grouped the
remaining programme into four sessions, and seeded the first one at `docs/handoff/Wave-2-1-2-2-Kickoff.md` (`WAVE-2.1..2.2`).
The statement above was true at the moment of this closure and is left as written; the live resume point is
`docs/handoff/current-handoff.md` §5.

What the next session needed was in `docs/handoff/current-handoff.md`:

1. a Stage-2 authorization (a human decision) if the advanced-intelligence work is to start, or
2. a Stage-1 refinement session named for the item it closes (`AGENTS.md` §7), seeded by `current-handoff.md` §5's
   carry-over list — `WI-0112` and `WI-0113` are the two the workbenches' limits point at first.
