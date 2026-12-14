# Wave Record · `WAVE-4.11` — The Valuation Board

**Session**: `Stage-4-Wave-4.11` (2026-12-14, `WI-0262` and `WI-0263`) · **Status**: `DONE` · **Tier**: **`P2`/`P3` read and
page** — no package, no migration, no new capability · Decision: none (the column set is the workbook's, `DEC-035` governs)

## The wave

The workbook's first sheet, as a page. Every earlier wave answers a question about *one* ticker; this one answers the question a
reader asks first — **which of these is worth doing anything about** — without opening each in turn: the close, the multiples,
the four method values, the three composites, the weighted value, the margin, the maximum entry and the required change on one
line, with the technical context beside it.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `ValuationBoardService` + `GET /api/valuation/board` | One read over the tracked tickers: the latest assessment, the current set (with its scenarios), the latest plan, the aggregates and the recorded sessions. Every cell is a `BoardCell` — a number or the named absence. The two derived cells are the workbook's own arithmetic and are labelled |
| The Review rule | A set whose method weights or probabilities do not sum to 1 is **not valued**: the row carries a Review naming **both sums**, as the workbook's own Review row does |
| `RelativeStrengthIndexCalculator` | Wilder's 14-session index over recorded closes, pure, with its edges stated: no loss → 100, flat → 50, too short → absent |
| `Pages/ValuationBoard.razor` (`/valuation`) | The 16 columns in the workbook's order, a **hand-written SVG range strip** per row, the technical-context row, the recorded tiers, and the disclosure. Bound only; the strip's proportions are geometry over recorded numbers |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1082 → 1087** passed / 0 failed (4 index facts, 1 board parity fact) |
| Integration | **246 → 248** passed / 0 failed (the valued row's derived cells; the unvalued row's absence and the 401) |
| Render | **admin 24 routes / 175 assertions**, **analyst 22 / 124**, both exit 0 |
| Smoke | **14 claims**, exit 0, on image `piq/webapi:3.4.0` |
| Migration | **none** — 16 / 55 tables on both stores |
| Image | **`piq/webapi:3.4.0`**, id `sha256:ee10fe36…`, **159 155 724 B**; pin bumped and the container recreated |

## Residual

* **The read is per ticker**: aggregates and sessions are read once per row, and the cohort once per row when the set names no
  peers. Bounded for the tracked handful, not a design for a thousand.
* **The peer median is P/E**, the measure the board's column names; the other measures stay in the cohort read.
* **The strip is the composites' range**, not a price axis.
* **The tiers are the latest plan's**; a ticker without one shows none, and the page says so.

## Next

`Session: Stage-4-Wave-4.12` — `WAVE-4.12`, `WI-0264` (the recorded assessment as a workbook in the sample's six-sheet layout,
with `D12` deciding how it is produced).
