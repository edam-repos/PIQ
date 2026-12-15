# Wave Record · `WAVE-6.4` — The Records Catch Up

**Session**: `Stage-6-Wave-6.4` (2026-12-15, `WI-0330`, `WI-0331`) · **Status**: `DONE` · **Tier**: records only — no code, no schema, no image ·
**Decision**: `DEC-196`

## The wave

Two records the register owed. Three of the source papers had no derived architecture document, so a reader had to open a Word file to learn why
the platform is shaped as it is. And the `ML.NET` question had sat open since the programme close. Neither changes what the platform does; both
change what a reader can find.

## What exists now

| Item | What it delivers |
| :--- | :--- |
| `WI-0330` | `PIQ-01-Investment-Intelligence-LMP.md`, `PIQ-03-Solution-Architecture.md`, `PIQ-08-UI-Taxonomy-and-Workbench.md` — each derived from its source paper and reconciled with the build: every pillar, component, zone and category mapped to where it lives, marked delivered or `PROPOSED`, with the papers' anticipations named as gaps |
| `WI-0331` | `DEC-196` — `ML.NET` is **not adopted**, with the three criteria that would reopen it; `WI-0149`/`WI-0322` close as **declined** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0/0** (unchanged) |
| Unit | **1119** passed / 0 failed (unchanged) |
| Integration | **266** passed / 0 failed (unchanged) |
| Render | **admin 24/179**, **analyst 22/128** (no page changed) |
| Smoke | **14 claims** |
| Seam | **7 checks** |
| Schema | **18** migrations / **56** tables (unchanged) |
| Image | unchanged at **`piq/webapi:3.4.18`** — nothing in the build changed |

## Findings recorded

* **The papers' chart stack is not the platform's.** The UI paper names Mermaid and Plotly; the platform draws the thesis tree and strips in
  hand-written SVG over the tokens (`DEC-063`, `DEC-132`). `PIQ-08-UI-Taxonomy-and-Workbench.md` records the divergence with its decisions rather
  than repeating the paper.
* **Three paper surfaces are still items.** A browser catalog read (`WI-0309`), the memory record's narrative (`WI-0310`) and the thesis-map
  dependency record (`WI-0315`) are `PROPOSED`; the taxonomy names them so the map is not mistaken for completeness.

## Residual

* **Documents age.** Status is as of this wave; the backlog remains the authority, and each document points at it.
* **`DECLINED` keeps its row.** The `ML.NET` record stays visible with its verdict, so the refusal is evidence rather than a silence.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is
decomposed.
