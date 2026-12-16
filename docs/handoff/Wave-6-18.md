# Wave Record · `WAVE-6.18` — The Cell Says the Workbench, Not the Column

**Session**: `Stage-6-Wave-6.18` (2026-12-16, `WI-0345`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead saw

Under the opportunities list's **Workbench** column, every cell said **Thesis workbench** — the column's own name again. The cell now says **Thesis**.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| The Workbench column's cell | `Thesis workbench` | **Thesis** |
| The standalone *Thesis workbench* buttons elsewhere | — | unchanged: they have no column header, so the full label stays |
| The gate | — | asserts every `.piq-table` link to `workbench/thesis` reads exactly **Thesis** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **273** passed |
| Render | **admin 24/189**, **analyst 22/138** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.32`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

## Residual

* **The gate looks at `.piq-table` links.** A non-table link that names the workbench differently is outside it.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort.
