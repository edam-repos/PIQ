# Wave Record · `WAVE-4.4` — The Four Methods

**Sessions**: `Stage-4-Wave-4.4..4.4` (2026-12-13, `WI-0245`) and `Stage-4-Wave-4.4..4.4-Refinement` (2026-12-14,
`WI-0246` + `WI-0247`) · **Status**: `DONE` · **Tier**: `Standard` (pure calculators; no table, no migration, no route, no
package) · **Decisions**: `DEC-181` (the input shape, the absence convention, the grid), `DEC-183` (the cohort, the third
measure, the bridge)

## The wave

`WAVE-4.4` turns the analyst's authored parameters into arithmetic. It was the only wave the backlog allowed to split, and the
split was declared before it opened: the discounted cash flow closed in one session, the multiples and the dividend/floor pair
in the next.

## What exists now

| Method | Calculator | What it produces, or why it does not |
| :--- | :--- | :--- |
| **DCF** | `DiscountedCashFlowCalculator` | `FCF₀ × (1+g)^t` discounted at the scenario's rate plus a Gordon terminal value, divided by the share count — with a **nine-cell grid** (±100 bp on the rate, ±50 bp on terminal growth) that *measures* the document's "20% to 30%" claim and reports what it measured. `r ≤ g_term`, a non-positive base, no share count and a horizon outside 1–15 are absences |
| **Multiples** | `PeerMultiplesCalculator` | P/E, P/S and EV/EBITDA per scenario, applied at the **cohort's median** for its own measure, each divided once and rounded once, each labelled *trailing twelve months*. The analyst's authored multiple is served beside the P/E median with its deviation and is **not applied**; no median is an absence. The enterprise value crosses to equity by the **named** `total debt − cash` bridge |
| **Dividend discount** | `DividendDiscountCalculator` | Gordon growth over the recorded trailing dividend; a **non-payer is an absence**, never a zero; `r ≤ g_div` names both rates |
| **Asset floor** | `AssetFloorCalculator` | `(assets − liabilities − authored preferred − authored intangibles) / shares`, labelled **Liquidation floor**, every missing term named, the two deductions taken from the set |

**One input record, four methods** (`DEC-181`): `ValuationMethodInputs` carries the aggregates, the three scenarios, the
set-level parameters and the set's version and fingerprint, so a calculator is a pure function that can be checked by hand and
attributed to a version. The cohort is a *read*, so it arrives as an argument (`PeerMultipleSet`), never as a field.

## The live numbers

| On the seeded record | Value |
| :--- | :--- |
| DCF (free cash flow 200, derived shares 10, growth 8%, discount 10%, three years, terminal 2.5%) | **316.5382** per share; measured moves **+15.5278% / −11.8716%** (rate) and **+6.2647% / −5.4816%** (terminal growth) |
| Multiples (three seeded peers, medians P/E 4.75, P/S 2.375, EV/EBITDA 4.4643) | **2 375 / 2 850 / 3 125.01** of value, and **237.5 / 285 / 252.501** per share after the recorded 600 of net debt |
| Dividend (trailing 2.00, 3% growth, 10% discount) | **29.4286** |
| Floor (5 000 − 3 000 − 100 − 400 over ten shares) | **150** |

## Finding recorded, not tuned

PIQ 09 §3.1 claims a ±1% move in the discount rate or a ±0.5% move in terminal growth changes a DCF value "by 20% to 30%". On
this input set the platform measured **+15.5% / −11.9%** and **+6.3% / −5.5%**. The answer says what it measured; no input was
tuned towards the document's range.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **990 passed / 0 failed** (973 before the wave's second half) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **229 passed / 0 failed** (225 before) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **21 routes / 147 assertions**, exit 0 (no page changed) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **none** — **13** on both stores |

## Residual

* **No route.** The four methods are served together by the assessment route (`WAVE-4.5`); today they are reachable through a
  suite or the assembler.
* **The floor is not in the composite.** The set's three weights cover peer/DCF/DDM; the floor travels beside them and
  `WAVE-4.5` must keep it out of the weighted mean.
* **The analyst's multiple is compared only with the P/E median** — a single authored price multiple cannot be compared with a
  P/S or an EV/EBITDA median.
* **The DCF's EV ÷ shares simplification is the document's own** and is named in every answer.

## Next

`Session: Stage-4-Wave-4.5` — `WAVE-4.5`, `WI-0248` (the spectrum and the probability-weighted composite) and `WI-0249` (the
recorded assessment row). Seed: `docs/handoff/Wave-4-5-Kickoff.md`.
