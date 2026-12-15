# Wave Record · `WAVE-6.13` — The Context Is Scaled Once

**Session**: `Stage-6-Wave-6.13` (2026-12-15, `WI-0340`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead asked

Reading the valuation board, the lead saw under each ticker:

> *Technical context — 50-session distance 593.66%, 200-session distance -4744.27%, 14-session index 83.3179, pattern PivotCleared. Context, not a signal.*

and asked whether the row is needed. It is — the board's design puts the technical context beside the verdict and labels it *context, not a signal* — but
the numbers were wrong: the served values were **5.9366**, **-47.4427** and **83.3179**, i.e. 5.94%, -47.44% and 83.3. The page multiplied
percentages that were already percentages, and printed the index to four decimals.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| 50- and 200-session distance | `Percent` (×100) → 593.66% | `PercentCell` (as served) → **5.94%**, **-47.44%** |
| Tier allocation | `Percent` (×100) → a 25% tranche read 2500.00% | `PercentCell` → **25.00%** |
| Margin (a fraction) | `Percent` → 20.00% | unchanged: 0.2 × 100 = **20.00%** |
| 14-session index | four decimals → 83.3179 | `Index` → **83.3** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1119** / **271** passed |
| Render | **admin 24/186**, **analyst 22/135** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.27`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

The gate asserts the formats and a sane magnitude (≤ 100%): a double scale cannot come back silently. Its first version was misplaced in the
*opportunities* block, failed on that route, and was moved to the board block — recorded because the gate caught the mistake.

## Residual

* **The line is still one sentence per row.** Removing it from the table would be a presentation decision (a disclosure row or a column), not a defect.
* **The magnitude bound is 100%.** A legitimate distance beyond that would fail the gate rather than pass silently — deliberate for a context line.
