# Wave Record · `WAVE-5.0` — The Pool Tells the Truth

**Session**: `Stage-5-Wave-5.0` (2026-12-14, `WI-0326`) · **Status**: `DONE` · **Tier**: **records only** — no source file, no
migration, no image · **Decision**: `DEC-188`

## The wave

Stage 4 closed with the platform complete through valuation. The next stage's pool, however, was a record rather than a plan: the
programme close lists 40 deferred items, three of its ids had been reused by later waves for different work (and are `DONE`),
most items existed only as prose bullets, and five item blocks still read `PROPOSED` while their waves had closed. This wave
turns that pool into an index a stage can be planned on.

## What exists now

| Piece | What it does |
| :--- | :--- |
| The **register** (backlog, Stage 5 §) | Every one of the close's 40 items with a verdict: **35 OPEN** with fresh ids `WI-0291` … `WI-0325` and their triggers, **4 DELIVERED** with the evidence, **1 DECLINED** (`WI-0068`) |
| The id rule | The close's reused ids keep their existing meaning; the open items take ids from `WI-0291`, so one id means one thing |
| The five reconciled blocks | `WI-0270`, `WI-0271`, `WI-0274`, `WI-0275`, `WI-0279` now read `DONE`, each line noting that its evidence is its wave table and closure |
| Stage 5's shape | `WAVE-5.0` (DONE, `EPIC-501`), `WAVE-5.1` the first real user (PROPOSED, `EPIC-502`, 6 items), `WAVE-5.2` real data (PROPOSED, `EPIC-503`, 8 items); the agent runtime is `EPIC-504`, Stage 6's |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0/0** (unchanged — the wave changes only the record) |
| Unit | **1090 passed / 0 failed** (unchanged) |
| Integration | **248 passed / 0 failed** (unchanged) |
| Render | **admin 24/179**, **analyst 22/128** (unchanged) |
| Smoke | **14 claims** (unchanged) |
| Seam | **7 checks** |
| Migration | **none** — 16 / 55 tables |
| Image | **`piq/webapi:3.4.3`** — no image built by this wave |

## Residual

* **The register is an index, not a second backlog.** Each open item's block is written by the wave that opens it.
* **`WAVE-5.1` is not authorized.** It is `Significant` and begins with the hosting decision; its six items stay `PROPOSED`.
* **The programme close is left as written**, as the record of 2026-11-26; `DEC-188` and the register are the correction.

## Next

`Session: Stage-5-Wave-5.1` — the first real user. Its first move is the hosting decision (a `DEC-` naming the target), then
`WI-0291` (the cloud arm) and `WI-0292` (the browser's credential path).
