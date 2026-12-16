# Wave Record · `WAVE-6.21` — The Rollback Leaves a Trace

**Session**: `Stage-6-Wave-6.21` (2026-12-16, `WI-0348`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: `DEC-200`

## What the lead asked

After `DEC-199` made a failed add all-or-nothing, the lead asked that the diagnostics show a **trace of what failed and what was rolled back**, not only the
reason.

## What changed

A failed onboarding now puts this on the diagnostics *Detail* line, after the reason:

> *`Rolled back: the new opportunity {id} and its identity were removed; N search document(s) and M artifact(s) were removed; … no ticker was kept.`*

If nothing had been written it says *no rollback was needed*; if the rollback itself failed it says so and logs an error. The server log carries the same counts.

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **276** passed |
| Render | **admin 24/189**, **analyst 22/138** |
| Smoke / Seam | **14** / **7** |
| Image | **`piq/webapi:3.4.35`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

## Next

The lead re-tests an add. `WAVE-5.1` remains `PROPOSED`; the next input the board waits on is the peer cohort.
