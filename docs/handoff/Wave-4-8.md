# Wave Record · `WAVE-4.8` — What Changed, and What Did Not

**Session**: `Stage-4-Wave-4.8` (2026-12-14, `WI-0254` and `WI-0255`) · **Status**: `DONE` · **Tier**: **`P3`**, with **one
column addition — migration 16** · **Decision**: `DEC-186`

## The wave

`WAVE-4.7` closed with the valuation visible. This wave is the question a reader asks next: **has anything moved since I last
looked, and is the price move one of the reasons?** PIQ 09 §5.6 says to reassess when the business changes rather than when the
price moves — which is only possible if the platform can say what changed. And §6's critique of third-party targets is turned
on the platform itself: somebody else's number may be quoted, never absorbed.

The only wave in Stage 4 that can be dropped without breaking a predecessor. It could not be dropped once the surface existed:
a panel that draws a value without saying whether it moved is a panel a reader has to re-derive by hand.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `ValuationComparisonCalculator` (`src/PIQ.Domain/Analytics/ValuationComparison.cs`) | Two recorded rows read side by side: every method reading joined by scenario and method with its old value, new value and delta; the two set versions diffed **parameter by parameter**; the close compared on its own; and *nothing changed* stated in a sentence when the fingerprints, the set and the close all match. Pure: no clock, no I/O, no subscription |
| The recorded close | `ValuationAssessments.LastClose`/`LastSession` and **migration 16** — the close each assessment saw, written from the aggregates the recording route already read, and still **outside** the evidence fingerprint. Without it a price move had only one end |
| `ExternalTargetModel` | The provider's `TargetPrice` quoted as **external**, with the source and retrieval instant read from the **ingestion record** that wrote the snapshot, and one label that says whose number it is. An absent snapshot or a non-positive target is a **named absence**, never a zero. The composite's input records carry no target field, so no method can read it |
| The panel | The comparison block (summary, moved methods, set changes, price statement) and the external block (value, source, as-of, or the absence), rendered apart from the platform's own arithmetic. No alert, no notification, no signal appears anywhere |

## The hand-checked numbers

| Case | Result |
| :--- | :--- |
| A moved discounted cash flow | **316.5382 → 320.0000**, delta **3.4618**, the peer multiple unchanged beside it |
| A price move that changed nothing | close **400 → 420**, **20** and **5.0000%** up, *no method's value changed … not a reason to reassess* |
| A set replacement | `marginOfSafety 0.15 → 0.2`, `scenarios[Base].discountRate 0.1 → 0.11`, versions **1 → 2** |
| The external figure | **520** from `fixture-provider / consensus` at `2026-01-06T12:00Z`; the weighted value and the evidence fingerprint unchanged by its presence |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **1063 passed / 0 failed** (1054 before; 9 new comparison facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **243 passed / 0 failed** (240 before; 3 new facts) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **23 routes / 166 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity analyst` | **21 routes / 115 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0, on image `piq/webapi:3.3.97` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **16** — `20261214133758_WAVE48_AssessmentClose`; **55** tables / **16** migrations on both stores |
| Image | **`piq/webapi:3.3.97`**, id `sha256:fdcc99d3…`, **159 043 884 B**; `compose.hosted.yaml` re-pinned and the container recreated |

## Finding recorded, not tuned

The wave's own name contract nearly contradicted itself. `WAVE-4.6`'s unit fact said **no field of a valuation answer may be
named target, recommendation or rating**; `WI-0255` requires the external figure in a field whose name says whose number it is.
The fact was not deleted: it was **refined** — the word *target* may appear only with the word *external*, and nothing may be
named recommendation or rating — and `DEC-186` point 7 records why. A contract test that is quietly dropped when it becomes
inconvenient is how a charter boundary erodes.

## Residual

* **The comparison reads the latest two rows.** A caller-named pair is a smaller addition the wave did not need.
* **A recorded close is only as old as its row.** Rows written before migration 16 have no close and the price move is reported
  absent rather than reconstructed.
* **The external figure's provenance is the ingestion record.** A snapshot written without one falls back to *the recorded
  market snapshot* with no date — named, not guessed.
* **The quote endpoint is still 401 on this host** (`WI-0208`); the present path is proved by the integration fact's own
  snapshot, not by a live provider.
* **No alert, and that is the design.** A reader asks; the platform does not watch (`D9`).

## Next

`Session: Stage-4-Wave-4.9` — `WAVE-4.9`, `WI-0257` … `WI-0259` (the cup and the handle). Seed:
[Wave-4-9-Kickoff.md](Wave-4-9-Kickoff.md). It inherits the recorded bars and the rule that a pattern says *when* while the
fundamentals say *whether*.
