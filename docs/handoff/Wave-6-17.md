# Wave Record · `WAVE-6.17` — The Button Sits With Its Control

**Session**: `Stage-6-Wave-6.17` (2026-12-16, `WI-0344`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead saw

On the valuation board the cluster read **Assess / All tracked** as a field (label above a select) with **Run** beside it — but *Run* sat between the two,
vertically centred on the whole field, so it looked shifted rather than on the select's row. The same relationship exists on the opportunity add form and
the thesis transition row.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| A row cluster holding a field | `align-items: center` — the button centred on label+control | `align-items: flex-end` — the button lines up with the control's bottom |
| The button beside a field | natural height | `min-height: 1.9rem`, the control's minimum |
| Where | per-page | `.piq-actions:has(> .piq-field)` and `.piq-sample-row:has(> .piq-field)` — no page named |
| The gate | — | measures the **Run** button against the scope select and the **Add opportunity** button against the ticker input: bottom and height within 1.5px |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **273** passed |
| Render | **admin 24/188**, **analyst 22/137** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.31`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

Recorded in the styling standard as **§10b**.

## Residual

* **`:has()` needs a modern browser.** An older engine falls back to the centred alignment — misaligned, never broken.
* **One cluster measured per page.** The rule is shared; a future container outside these classes would need its own rule and assertion.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort.
