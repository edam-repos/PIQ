# Wave Record · `WAVE-4.9` — The Cup and the Handle

**Session**: `Stage-4-Wave-4.9` (2026-12-14, `WI-0257` … `WI-0259`) · **Status**: `DONE` · **Tier**: **`P2` analytics and one read
route** — no schema, no migration, no package, no provider call · **Decision**: `DEC-187`

## The wave

`DEC-175` admitted pattern-based analytics as the updated PIQ 09 §3.5 defines them. This wave is the measurement: a shape over
recorded sessions, reported as a **state**, its geometry and the projections the pattern itself defines — with every tolerance
named and attributed, and with the document's own boundary kept: *the pattern says when, the fundamentals say whether.*

It is the first wave in the stage that adds a method which is **not a valuation**. That is why half of it is a boundary: the
detector reads bars, the valuation reads statements, the set and the closes, and the two never meet.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `CupAndHandleRuleSet` (`src/PIQ.Domain/Analytics/CupAndHandle.cs`) | 16 tolerances, each with a value and a **source**: the document's five exactly as §3.5 states them (retracement ⅓–½, breakout +40%, stop 5–8%) and the platform's eleven (depth floor, minimum sessions, rim symmetry, U-shape proximity, prior uptrend, handle length, declining volume, window). An identity, a version and a content fingerprint; an override is a **new** rule set with a new fingerprint |
| `CupAndHandleDetector` | A pure function over the bars and the rule set it is handed: rims, bottom, depth, cup length, U-shape count, prior uptrend, handle low/retracement/volume/length, and the pivot cleared by a close on the breakout volume. Returns `CupForming`, `HandleForming`, `PivotCleared` or `NotAPattern` with the **first** condition that failed, in a fixed order. A series shorter than the rule set's minimum is a **named absence**, not a verdict |
| The projections | Target = pivot + depth, exactly; the stop is a **distance** `(pivot − handle low) ÷ pivot`, reported **in** or **out of** the document's 5–8% band rather than adjusted; the statement says the projections are the pattern's own and *not an instruction* |
| The route | `GET /api/opportunities/{id}/technical/cup-and-handle` (`Opportunity.Read`): the state, the geometry, the projections, the rule set with every tolerance and its source, and a fingerprint of the bars read. **200 / 404 / 401**; no provider, no write |
| The boundary | structural: the composite's input records carry no pattern type, no valuation calculator takes or returns one, and the service reads bars only |

## The hand-checked numbers

On the 120-session series (left rim **100** at session 10, rounded bottom **88**, right rim **100** at 100, handle **94.5** for
18 sessions, clearing close **101** at 119):

| Piece | Value |
| :--- | :--- |
| Depth | **12** (0.12 of the rim) |
| Cup length | **90** sessions |
| U-shape sessions | **7** within 15% of the depth above the bottom |
| Handle retracement | **(100 − 94.5) ÷ 12 = 0.4583** |
| State | **HandleForming** — the close cleared the pivot and the flat ingestion volume did **not** confirm it (`breakoutVolume` named) |
| Target | **100 + 12 = 112** |
| Stop distance | **(100 − 94.5) ÷ 100 = 0.055**, inside the document's band |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **1078 passed / 0 failed** (1063 before; 15 new facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **246 passed / 0 failed** (243 before; 3 new facts) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **23 routes / 166 assertions**, exit 0 (no page changed) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0, on image `piq/webapi:3.3.98` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **none** — **16** migrations / **55** tables on both stores |
| Image | **`piq/webapi:3.3.98`**, id `sha256:8d9f4c4f…`, **159 087 592 B**; `compose.hosted.yaml` re-pinned and the container recreated |

## Finding recorded, not tuned

Two readings had to be chosen, and both are recorded rather than buried: the U-shape's *"within 15% of the bottom"* is measured
against the **cup depth** (the price reading would include nearly every session and let a V through), and the right rim
**excludes a bar that has already closed above the left rim** (otherwise the breakout becomes the rim and can never clear it).
Both are in `DEC-187` and in the code beside the measurement they change.

## Residual

* **The window is the rule set's 120 sessions.** A longer shape is measured over its most recent window, and `SessionsRead` says
  how many.
* **The 50-session average is the sessions before the clearing close**, the document's phrase read literally.
* **No overlay.** The chart draws the bars; the geometry is drawn on them in `WAVE-4.10`, with no package and no client-side
  arithmetic (`DEC-035`).
* **The integration series is a fixture**, ingested through the platform's chart reader and deleted with its opportunity — a
  shape, not a recommendation.

## Next

`Session: Stage-4-Wave-4.10` — `WAVE-4.10`, `WI-0260` (the shape drawn over the bars it was measured on). Seed:
[Wave-4-10-Kickoff.md](Wave-4-10-Kickoff.md). It inherits a served detection with a geometry, a rule-set identity and a bars
fingerprint, and a chart that already renders the bars.
