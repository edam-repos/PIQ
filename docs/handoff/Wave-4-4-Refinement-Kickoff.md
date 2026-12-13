# Wave Kickoff · `WAVE-4.4-Refinement` — The Multiples, the Dividend Discount and the Asset Floor

**Session**: `Session: Stage-4-Wave-4.4..4.4-Refinement` · **Tier**: `Standard` (two more pure calculators and their facts; **no
table, no migration, no route, no package**) · **Status**: `PROPOSED`, ready to open

## Why this session, and why the wave split here

`WAVE-4.4` was the only wave the backlog allowed to split, and the split was declared before it opened. `Session:
Stage-4-Wave-4.4..4.4` delivered `WI-0245` — the discounted cash flow and its measured sensitivity grid — and closed with the
wave **`IN PROGRESS`**. This session takes the other two calculators, which read the same input record and the same assembler,
so it starts from plumbing that is already proved. Its session id uses the seam's range form because `Stage-4-Wave-4.4` and its `-Refinement` are already history rows for this wave.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0246` | The multiples over the recorded cohort | P/E from TTM net income × the peer median; P/S from TTM revenue × the peer median; EV/EBITDA where `WAVE-4.2` made both components derivable — each per share, each labelled **TTM**, each absent naming the component or the median it lacks. Uses the **authored** cohort where the set names peers, and says which basis it used. |
| `WI-0247` | The dividend discount and the asset-based floor | The Gordon value from the recorded dividend events (`r ≤ g_div` → absence; a non-payer → absence naming that no dividend was recorded, **never** a zero), and the net tangible floor `(assets − liabilities − authored preferred − authored intangibles) / shares`, labelled a **liquidation floor**, absent per missing term. |

## What exists (do not rebuild)

* **`ValuationMethodInputs`** — the one record the methods read (`DEC-181`): the aggregates, the three authored scenarios (with
  growth, discount, **peer multiple** and dividend growth), the set-level parameters, and the set's version and fingerprint.
  `ValuationMethodInputService` assembles it; a calculator is a pure function of it.
* **`DiscountedCashFlowCalculator`** — the pattern to copy: a named absence per missing fact, four-decimal rounding once at
  the boundary, a `Basis` and a `Note` that name the document's simplification.
* **`ValuationInputService.GetCohortAsync`** — the cohort read. It prefers the **authored** peers when the current set names
  them, reports `AuthoredPeers` and `AuthoredMedians` (**one median per metric**), and answers the tracked medians as *not
  read* with the reason when the authored set is the cohort.
* **The aggregates** — `FreeCashFlow`, `Revenue`, `NetIncome`, `Eps`, `OperatingIncome`, `DepreciationAndAmortization`,
  `DividendsPerShare` (with its source), `SharesOutstanding` (with its source), `LastClose` and the balance-sheet `Stocks`.

## Binding constraints

* **Read `docs/architecture/PIQ-08-UI-Styling-Standard.md` first** if this session touches a surface (it should not: the four
  methods are calculators), and follow it if it ever does — one control style, tokens only, no inline styles, bounded lists.
* **The four methods are pure arithmetic in `PIQ.Domain/Analytics/`.** No database, no `IConfiguration`, no clock, no provider.

* **Per-share, once.** Every multiple produces an enterprise or equity value that is divided by the share count once and
  rounded once. The `Basis` says which median, which metric and which source produced it.
* **TTM is a label, not a footnote.** Every multiple the answer serves states that it is trailing-twelve-month and therefore
  backward-looking (`ValuationInputService.CohortNote` already says it; the method's note must too).
* **A median is only as good as its cohort.** Below three assessable peers it is absent (`PeerMultipleCalculator.MinimumPeers`)
  and the method must say so rather than compute from two.
* **The asset floor is a liquidation floor**, never a going-concern value; its label says so, and the two authored deductions
  are taken from the set rather than assumed zero.
* **A non-payer is not worth zero.** No recorded dividend → the DDM is absent with that reason.
* **No route, no recommendation, no target.** The assessment route is `WAVE-4.5`'s.

## Decisions to take on day one

1. **How a method takes its cohort.** `DEC-181` says a cohort is a *read*, not a parameter, so a calculator takes it as its
   own argument. Recommendation: one `PeerMedianSet`-style argument (the medians keyed by measure, with their counts and
   sources) rather than the whole cohort model, so the calculator cannot re-derive a median of its own.
2. **Which median for EV/EBITDA.** The authored peer references carry `P/E` or `P/FFO` only (`DEC-179`). Recommendation:
   admit **`EV/EBITDA`** as a third authored metric (the column is a string, so no migration) *and* accept the tracked
   cohort's median when it exists — then say which was used. Do not pool metrics: an EV/EBITDA must never be averaged with a
   P/E.
3. **The equity bridge, again.** P/E and P/S produce equity values directly; EV/EBITDA produces an **enterprise** value. The
   document does not state a bridge. Recommendation: implement `EV − (total debt − cash)` as the bridge for EV/EBITDA **and
   name it**, because unlike the DCF (where §3.2 says `value = PV / shares` explicitly) nothing in the document says the EV
   multiple is an equity value; record the asymmetry in `DEC-183` so it is a decision rather than an inconsistency.
4. **Whether `WI-0247` fits.** It is the smaller half; decide at the start whether the session carries both.

## Verified commands

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.89
# then bump compose.hosted.yaml's pinned tag to 3.3.89, or the container keeps running the previous image:
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Invoke-HostedSmokeTest.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin
pwsh -File tools/Verify-SessionSeam.ps1
```

## Known traps (paid for so far)

* **`compose.hosted.yaml` pins the image tag.** Building `3.3.89` and recreating without editing the pin runs the **previous**
  image. Check `docker inspect piq-hosted-api --format "{{.Config.Image}}"` after every recreate.
* **The integration store is shared.** A cohort read over the *tracked* sector will see whatever other suites left; assert over
  a sector unique to the test, or over the authored cohort.
* **A stated median below three peers is an absence**, not a number — and `PeerMultipleCalculator.Median` already refuses it.
  Reuse it; a second median would disagree with the first.
* **`ApplyDefaultDecimalPrecision` skips `decimal?`**; a nullable decimal needs `HasPrecision` explicitly (no schema here, but
  the pattern matters if a column is added).
* **`String.Replace` in a PowerShell edit replaces every occurrence** — prefer the `edit` tool with a unique anchor, and parse
  the script afterwards.
* **A plain `@bind` listens to `change`, not `input`** (a render-script trap, if a page is touched).
* **`[InlineData(null)]` crashes the in-process runner**; write a separate `[Fact]`.
* **`dotnet ef` with `--no-build` uses the Debug output** — build Debug first if the model changes (it should not here).
* **A Razor attribute with nested double quotes must use single-quoted attributes.**

## Definition of Done

`WI-0246` and `WI-0247` `DONE` with evidence in `backlog-index.md`; unit facts per multiple, per absence and for the floor's
arithmetic against a hand-computed example; integration facts that compute on the real store with a recorded set (say which
ticker and give the numbers); Release **0/0**; both suites green; smoke and render recorded; `current-handoff.md` and a
history row; `Verify-SessionSeam.ps1` exit 0; and **`WAVE-4.5` unblocked** with all four methods producing a value or a named
absence per scenario.

## First three moves

1. Read `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §3.3–3.5 (the multiples, the Gordon value and the
   floor) and `docs/handoff/Wave-4-3.md` (what the set carries) plus `docs/validation/validation-index.md` (`WAVE-4.4`,
   `WI-0245`) for the pattern.
2. Write the day-one decision (`DEC-183`) for the cohort argument, the third authored metric and the EV → equity bridge —
   **before** the first calculator.
3. Build `WI-0246` only: the multiples calculator and its facts, then stop, commit, and record the numbers before `WI-0247`.




