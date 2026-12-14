# Wave Record · `WAVE-4.10` — The Pattern on the Chart

**Session**: `Stage-4-Wave-4.10` (2026-12-14, `WI-0260`) · **Status**: `DONE` · **Tier**: **`P3` surface** — no package, no
migration, no client-side arithmetic · Decision: none (the kickoff's questions were settled inside `WI-0260`)

## The wave

`WAVE-4.9` made the shape measurable. This wave draws it: the two rims, the bottom and the handle's low as points, the pivot and
the pattern's projected target as levels, over the recorded bars — only when the detection says there is a shape, and never with
a number the browser computed.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `PiqCupAndHandleOverlayProjection` | Projects the served detection into four points and two levels. A `NotAPattern` or a named absence projects to **null**, so nothing is drawn |
| `PiqPriceChart` | Takes the detection, passes the overlay as a **third payload** (a fourth argument, not a fifth export), and renders a labelled note and overlay block carrying `data-state` and `data-pattern` for the gate |
| `piq-price-chart.js` | Draws a dashed line with point markers over the measured sessions and price lines for the pivot and the target, in `--piq-caution`; removes both when the detection is not a pattern; redraws on a theme change |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1078 → 1082** passed / 0 failed (4 new facts) |
| Integration | **246 passed / 0 failed** (the detection route was proved in `WAVE-4.9`) |
| Render | **admin 23 routes / 169 assertions**, exit 0 — the overlay present with `PivotCleared` |
| Smoke | **14 claims**, exit 0, on image `piq/webapi:3.3.99` |
| Migration | **none** — 16 / 55 tables on both stores |
| Image | **`piq/webapi:3.3.99`**, id `sha256:38272683…`, **159 123 088 B**; pin bumped and the container recreated |

## Residual

* **The gate's shape is a fixture.** The render fixture seeds a 120-session qualifying series from 2027-01-01 in the disposable
  hosted store; it is a shape, not a market, and it is destroyed with the volume.
* **The overlay does not fill the cup.** It draws the measured points and the two levels; the shape between them is the recorded
  candles.
* **No legend beyond the lines' titles.** The labels travel on the price lines and in the note; a richer legend is a future
  decision.

## Next

`Session: Stage-4-Wave-4.11` — `WAVE-4.11`, `WI-0262` and `WI-0263` (the valuation board). Seed: the backlog section, which the
wave's session loads directly.
