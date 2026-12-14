# Wave Record · `WAVE-4.14` — The Space Between Controls

**Session**: `Stage-4-Wave-4.14` (2026-12-14, `WI-0269` and the discovered `WI-0280`) · **Status**: `DONE` · **Tier**: **`P3`
styling** — no package, no new component, no migration · Decision: none (`WI-0268` had already recorded the rule and the audit)

## The wave

One rule for the space between controls that follow one another, applied to every cluster the audit named, and **measured** —
the item's whole point is that a spacing claim without a number is an opinion. `WI-0268` wrote the rule and the audit; this wave
applies it and has the render gate read the pixels.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| The scale | `--piq-control-gap: 0.5rem` and `--piq-block-rhythm: 1rem`, beside the palette tokens |
| The clusters | `.piq-actions` (one definition, `gap` + `margin-block`, children's margins zeroed), `.piq-sample-row`, `.piq-detail-tags`/`.piq-detail-facts`, and the settings dialog's theme/trace rows — all take the token instead of their own decimals |
| The measurements | the render gate asserts the cluster's computed **gap 8px**, the space between two adjacent controls **8px**, the **margin-block 16px**, and the detail page's cluster **8px** — four assertions, both identities |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1090 passed / 0 failed** (the change is styling; no test added) |
| Integration | **248 passed / 0 failed** |
| Render | **admin 24 routes / 179 assertions**, **analyst 22 / 128**, both exit 0 |
| Smoke | **14 claims**, exit 0, on image `piq/webapi:3.4.3` |
| Migration | **none** — 16 / 55 tables on both stores |
| Image | **`piq/webapi:3.4.3`**, id `sha256:dd4da9e7…`, **159 162 061 B**; pin bumped and the container recreated |

## Finding recorded, not tuned

The first version of the geometric assertion failed the **whole dashboard route** — and the failure was not the CSS: the
assertion searched for a cluster and returned *few* because the dashboard's action row holds a single control. The gate was
right to fail it; the assertion was wrong to assume two. It now walks the clusters and measures the first one that actually has
two visible controls, and the run proves it. A "no cluster has two controls" gate would have passed forever without measuring
anything.

## Residual

* **The tokens are asserted at the root font size** (0.5rem = 8px, 1rem = 16px). A reader's base-font change moves the pixels;
  the tokens are the rule.
* **The audited clusters are the ones the audit named.** A new control row must take `.piq-actions` or the token; the gate only
  measures the clusters it visits.
* **No inline margins** were found, and none were introduced.

## Next

`Stage 4` is complete with this wave. The backlog's wave table ends here, so the next session is a **Stage 5 planning session** —
there is no next-wave kickoff to write until the next stage is decomposed.
