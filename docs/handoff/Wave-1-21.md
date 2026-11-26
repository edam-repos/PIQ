# Wave Handoff Record · `WAVE-1.21` — Hardening & Cost Closure

**Session**: `Stage-1-Wave-1.21` · **Date**: 2026-11-26 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.21` · wave range `WAVE-1.21` · item range `WI-0100`, `WI-0105`, `WI-0098`
**Successor**: `docs/handoff/Wave-1-22-Kickoff.md` (`WAVE-1.22`, entry item `WI-0102`)

## Scope

A closure wave, on the `WAVE-1.8` precedent (`DEC-073`): three items, each created or exposed by an earlier wave and each
too small for a session of its own — a live defect in a page an analyst uses (`WI-0100`), a cost `WAVE-1.18` measured
(`WI-0105`), and a standing ambiguity in the gate itself (`WI-0098`). No package, no migration, no route, no new component.

Four decisions were recorded **before the first edit**, which was the wave's day-one requirement:

- **`DEC-074` — the loop is fixed in the container, and every caller is audited.** A page-level rule ("never select what
  you loaded") would leave the container publishing a non-change for the next caller; the defect is the container's
  contract, so the fix is too. The three callers were audited rather than assumed, and none needed a change.
- **`DEC-075` — the selection is the `(OpportunityId, Symbol)` pair.** A ticker rename with the same identifier is a real
  change the shell must draw; a blank symbol is the same absence as `null`. The `_disposed` early return stays first, so
  the `WI-0045` disposal contract is untouched and its four facts pass unchanged.
- **`DEC-076` — the chart publish is trimmed, not accepted.** Only what the wrappers cannot load: the `plotly-basic`
  build, the 49 ApexCharts locale files, the Ignite UI add-on. Every engine the client actually loads stays, at the same
  package versions.
- **`DEC-077` — `global.json` pins the 11.0.1xx band.** Pinning 10.0.404 was rejected on the record: it would silently
  change the compiler and analyzer set every "zero warnings" claim refers to.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0100` | `SelectOpportunity` publishes only on a real change; the pages that select what they loaded are audited | `DONE` |
| `WI-0105` | The chart packages publish builds and locales the client never loads | `DONE` (trimmed) |
| `WI-0098` | Pin the SDK the gate runs on | `DONE` |

## What changed

- **The container (`WI-0100`).** `PIQ.Client.Shared/PiqSessionState.cs`: `SelectOpportunity` normalises a blank symbol to
  `null`, compares `(SelectedOpportunityId, SelectedSymbol)` and returns without raising `Changed` when nothing changed.
  That is the whole fix — `Pages/OpportunityDetail.razor` is **unchanged**, because the page is where a deep link learns
  the canonical identifier and symbol, and with the container fixed its second load publishes nothing. The loop becomes
  one bounded extra read per navigation. Five facts added to `tests/PIQ.UnitTests/Client/PiqSessionStateTests.cs`,
  including one shaped like the page itself (`APageThatSelectsWhatItLoadedLoadsOnceMoreAndStops`: **2** loads, not an
  unbounded sequence).
- **The publish (`WI-0105`).** `PIQ.Client.Wasm.csproj` gains a `PiqExcludeChartAssetsTheClientCannotLoad` target that
  removes exactly three `StaticWebAsset` families, with a comment naming `DEC-076`. Publish fell from **381 files /
  39 343 143 B (37.52 MB)** to **225 files / 37 369 717 B (35.64 MB)** — **156 files / 1 973 426 B** removed.
  `tests/PIQ.UnitTests/Client/PiqChartBundleTrimTests.cs` (3 facts) pins the exclusions, the kept engines and the two
  assumptions that make the trim safe (`UseBasicVersion` and a chart locale are set by no component).
- **The gate (`WI-0098`).** Repository-root `global.json`: `11.0.100`, `rollForward: latestPatch`,
  `allowPrerelease: false`. `dotnet --version` from the root reports **11.0.100**; with the pin set to an absent band the
  same command fails with *"A compatible .NET SDK was not found."*, so the pin fails closed.

## Decisions recorded

`DEC-074`, `DEC-075`, `DEC-076`, `DEC-077` — all in `docs/handoff/decisions-log.md`, all taken at the session open.
`DEC-076` corrects the `WAVE-1.18` record's "62 locale files": the package ships **49**.

## Validation

`docs/validation/validation-index.md` § `WAVE-1.21`. Numbers, not adjectives:

| Check | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release` | **0 warnings / 0 errors** |
| Unit | **437 passed / 0 failed** (429 at open + 8 new facts) |
| Integration | **119 passed / 0 failed** (unchanged) |
| Session seam | **7 checks passed, exit 0** |
| Publish | **225 files / 37 369 717 B** (was 381 / 39 343 143) |
| Secret scan | **225 files**, 9 `.env` values, **0 hits** |
| Host facts | every loaded asset **200**, every excluded path **404**, deep links **200** |
| Schema | **47 tables / 7 migrations** — unchanged |

## Discoveries logged, not absorbed

- **`WI-0106`** (`PROPOSED`) — the **Plotly wrapper assembly** is **5 082 393 B** (852 728 brotli) in the published
  `_framework`, larger than the engine it wraps, so three trace types (`Surface`, `HeatMap`, `Bar`) can be declared in C#.
  The trim removed 1.88 MB; the wrapper is the largest remaining single download, and paying it down is a `DEC-069`-style
  interop decision, not a config change.
- **`WI-0107`** (`PROPOSED`) — the README's delivery-state paragraph says `WAVE-1.4` is next (eight waves stale) and its
  test command is `dotnet test`, which cannot start the VSTest host. Only the prerequisite line this wave falsified — the
  SDK version — was corrected here; the rest is logged, not absorbed.

No other discovery was absorbed and no scope was widened: `WI-0096` (a component-test package) stays `PROPOSED` and was
**not** added — the defect was proven by a container fact that models the page, not by rendering it.

## Next

`WAVE-1.22` — `WI-0102`, the recorded moving-average line. Seed: `docs/handoff/Wave-1-22-Kickoff.md`. It is a platform
analytic (the platform computes over recorded bars and serves the series with its evidence), followed by `WAVE-1.19`
(Mermaid) and `WAVE-1.20` (workbenches), the order `DEC-073` records.
