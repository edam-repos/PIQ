# Wave Record · `WAVE-6.7` — The Ticker Is the Cell

**Session**: `Stage-6-Wave-6.7` (2026-12-15, `WI-0334`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## The wave

The valuation board's row header printed the ticker **and** the company name on two lines, so the first column sized itself to the longest company name
(*Taiwan Semiconductor Manufacturing Company Limited*) and a cell named for the ticker carried a second fact. The cell is now the ticker; the name is the
hover.

## What changed

| Piece | What it does now |
| :--- | :--- |
| The row header | `<a title="Apple Inc." aria-label="AAPL — Apple Inc." data-role="board-ticker">AAPL</a>` — the ticker alone, still a link to the opportunity |
| The name | on hover through `title`, and read by assistive technology through `aria-label`; the `piq-muted` line is gone |
| The gate | asserts the ticker cell has no space, a non-empty title, and no name element beside it: **admin 24/182**, **analyst 22/131** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **266** passed / 0 failed |
| Render | **admin 24 routes / 182 assertions**, **analyst 22 / 131**, both exit 0 |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.21`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## Residual

* **A hover is not visible on touch.** A phone reader gets the ticker and the `aria-label`; the name is not printed — the trade the user asked for.
* **The gate selects the first ticker.** Every row uses the same markup; a diverging row would need its own assertion.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is decomposed.
