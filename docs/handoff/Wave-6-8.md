# Wave Record · `WAVE-6.8` — The Group-Scoped Valuation Pass

**Session**: `Stage-6-Wave-6.8` (2026-12-15, `WI-0335`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: `DEC-197`

## The wave

A newly tracked ticker showed named absences across the valuation board until its assessment and assumptions existed. The lead's direction was precise: never
assess an arbitrary list of registered tickers — the **selected group**, or every tracked ticker when no group is selected. This wave adds that pass, planned
before it runs.

## What exists now

| Piece | What it does |
| :--- | :--- |
| `IValuationPassService` / `ValuationPassService` | resolves the scope (group membership at run time, or every tracked ticker with archived excluded unless asked), reads each ticker's assumptions for readiness, and runs the existing metrics and valuation assessments |
| `GET /api/valuation/pass/plan` | states the scope, every target's readiness and the counts, writing nothing |
| `POST /api/valuation/pass` | runs it: `assessed`, `skipped` and `failed` per ticker, each with a detail |
| The board control | an **Assess** picker (*All tracked* plus each group) and a **Run** button, showing the plan/run sentence and reloading the board |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **266 → 269** passed / 0 failed |
| Render | **admin 24/184**, **analyst 22/133**, both exit 0 |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.22`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## Findings recorded

* **A skipped ticker is the honest outcome.** The pass cannot author the analyst's assumptions, so a ticker without them is reported by name rather than
  assessed from a default. The report's sentence says so, and the plan says it before anything runs.
* **A stale assembly fooled the first run.** The plan route answered 500 because the test host loaded the previous Application build; rebuilding the test
  project turned it green. Recorded because "build the solution" was not enough for the in-process host.

## Residual

* **A skipped ticker stays skipped** until the analyst records the assumptions in the valuation panel and runs the pass again.
* **Every ready ticker is assessed on every run** — the assessment is a snapshot, deliberately, but a run is not free at scale.
* **No run row.** The assessments carry the principal and instant; the pass itself is not persisted, so the report a caller kept is the record of what it
  touched.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is decomposed.
