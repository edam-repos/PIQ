# Wave Record · `WAVE-6.15` — The Fixtures Are Not Work

**Session**: `Stage-6-Wave-6.15` (2026-12-16, `WI-0342`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none (a scope correction)

## What the lead said

Fixture and unresolved rows (`SMOKE-*`, `UNKNOWN`) appeared in a valuation pass. They are not securities a reader sees, and **no work is required on
them**. The pass now says so by leaving them out and naming the rule.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| The pass scope | read the opportunities table directly, so `SMOKE-ZZ` was planned, given a default and reported skipped | scoped by `OpportunityVisibility` — fixture prefix, no resolved exchange, malformed symbol are out of scope |
| The plan and report notes | silent about excluded rows | carry `ExcludedNote`: *"Rows the platform does not show — the fixture prefix SMOKE-*, a symbol that never resolved to an exchange such as UNKNOWN … are outside the valuation scope: they are not work, and they get no default and no assessment."* |
| The board note | — | says such rows are not rows on the board |
| A test | — | creates a `SMOKE-*` row and a row with its exchange cleared; neither appears in the plan or the report and neither gets a default |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1120** passed / 0 failed |
| Integration | **272 → 273** passed / 0 failed |
| Render | **admin 24/186**, **analyst 22/135** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.29`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

## Residual

* **A leftover provisional default on `SMOKE-ZZ`** from the run before this exclusion remains in the store. The row is hidden and the pass no longer
  touches it; removing it is a one-line data change awaiting the lead's word.
* **A group naming a hidden ticker** would silently leave it out of a group pass — the visibility rule applies there too.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort.
