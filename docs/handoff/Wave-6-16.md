# Wave Record · `WAVE-6.16` — The Context Is a Look, Not a Line

**Session**: `Stage-6-Wave-6.16` (2026-12-16, `WI-0343`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead saw

Every ticker on the valuation board carried a second line — *"Technical context — 50-session distance 5.94%, 200-session distance -47.44%, 14-session
index 83.3, pattern PivotCleared. Context, not a signal."* — doubling the table's height. The lead asked for an **info icon at the end of each row**
instead, with no column header and the sentence on hover.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| The line | a `tr` under every row | gone; a row appears only when a **review** or an **absence** must be shown |
| The technical context | the sentence, printed | a ⓘ icon in a narrow last column (its header is visually hidden), one per row |
| The sentence | visible text | the icon's `title` and `aria-label`, so hover and a screen reader both get it; the icon is focusable |
| The gate | read `[data-context] .piq-muted` | asserts no `tr[data-context]`, one icon per row, the tooltip formatted as before, equal to the accessible name, cell text empty |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **273** passed |
| Render | **admin 24/186**, **analyst 22/135** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.30`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

## Residual

* **A hover tooltip does not open on touch.** The icon is focusable and its accessible name is the sentence, but a touch reader sees the ⓘ until they focus it.
* **An absence row still appears** where a ticker has no assessment; that is the honest absence, not the technical line.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort.
