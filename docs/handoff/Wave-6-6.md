# Wave Record · `WAVE-6.6` — The Scorecard Is a Look, Not a Sentence

**Session**: `Stage-6-Wave-6.6` (2026-12-15, `WI-0333`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## The wave

The screening grid's last column held a `piq-button` whose text was **Read live scorecard** — a sentence repeated in every row, widening a table that is
already the widest on the platform, for one action. A row action is a look, not a sentence.

## What changed

| Piece | What it does now |
| :--- | :--- |
| The cell | a `.piq-icon-button` with a hand-written eye `svg.piq-icon` (18px, `currentColor`, `aria-hidden`), no visible text |
| The accessible name | `title` and `aria-label` read *Read the live scorecard for {symbol}* — a pointer or a screen reader still hears what the eye does, for which row |
| The header | **Scorecard**, not **Live scorecard**: *live* distinguishes the read from the recorded assessment, which the section heading and the accessible name already say |
| The gate | asserts the cell is an icon with an accessible name and no text: **admin 24/181**, **analyst 22/130** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **266** passed / 0 failed |
| Render | **admin 24 routes / 181 assertions**, **analyst 22 / 130**, both exit 0 |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.20`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

One failure on the way, recorded rather than hidden: the first version of the new assertion had a PowerShell-mangled JavaScript string (`','text='`),
which the gate reported as `SyntaxError: Unexpected identifier 'text'` on the screening route — the assertion was fixed and the route went green.

## Residual

* **An icon is a shape, not a label.** A reader who has never seen an eye must hover or use a screen reader; that is the trade the user chose, and the
  `title` covers it.
* **The gate matches the action's `data-action`.** A future control that reuses the eye without that attribute is outside the assertion.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is decomposed.
