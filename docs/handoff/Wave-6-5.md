# Wave Record · `WAVE-6.5` — The Cell Says the Value, Not the Column

**Session**: `Stage-6-Wave-6.5` (2026-12-15, `WI-0332`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none (a styling rule, recorded in the
standard)

## The wave

Several tables rendered each cell as `<column name> <value>` — `Predictability 62` under a header that already said **Predictability** — which cost the
row a word of width for no information. The bug lived in the two components every table reuses: `PiqScoreBadge` and `PiqStatusTag` always drew a label
beside their value, so a screen that put them under a named column repeated that column's name.

## What changed

| Piece | What it does now |
| :--- | :--- |
| `PiqScoreBadge` / `PiqStatusTag` | `Label` is optional; without one they render the value alone and keep a tooltip that names what is measured |
| **12** table cells | lost their repeated label: the dashboard assumptions grid, the opportunities list (thesis health, confidence, lifecycle, tracking), the memory hits, the risk and chain tables, the screening grid |
| The styling standard | **§10a** states the rule and its exceptions: header chip rows, scorecard tile groups, the component gallery, and `aria-label` (an accessible name is not visible text) |
| The render gate | asserts that **no** `.piq-badge-label`/`.piq-status-label` sits inside a `.piq-table` cell |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **266** passed / 0 failed |
| Render | **admin 24 routes / 180 assertions**, **analyst 22 / 129**, both exit 0 |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.19`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## Residual

* **The assertion covers `.piq-table`.** A table that does not carry the class is outside the measurement; the standard names the class as the rule's
  carrier, so a new table takes it.
* **A badge keeps a tooltip.** A pointer or a screen reader still hears *Predictability: High*; only the visible cell lost the word.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is decomposed.
