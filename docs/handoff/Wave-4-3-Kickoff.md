# Wave Kickoff · `WAVE-4.3` — The Assumptions Are Authored and Versioned

**Session**: `Session: Stage-4-Wave-4.3` · **Tier**: `Significant` (a new recorded aggregate and a migration) · **Status**: `PROPOSED`, ready to open

## Why this wave, and why the last session stopped

`WAVE-4.3` is the gate on the whole valuation chain. `WAVE-4.1` and `WAVE-4.2` made the platform *derive* market
capitalisation, enterprise value and EBITDA from recorded facts; `WAVE-4.5`–`WAVE-4.12` (composite, board, workbook) need
the **authored** parameters that no provider supplies. Until this wave lands, DCF, DDM and the asset floor have every input
except the ones only the analyst can give, so they stay honestly absent.

The previous session (`Stage-4-Wave-4.17`) closed eight waves and its remaining budget could not carry a `Significant` wave;
`AGENTS.md` §7 says do not absorb the next wave — this brief is the alternative.

## Scope

| WI | Title | What "done" means |
| :--- | :--- | :--- |
| `WI-0243` | The authored assumption set, versioned and audited | An immutable, versioned set per opportunity: scenarios (probability, growth, discount, peer multiple, dividend growth), the opportunity's horizon, terminal growth, margin of safety, the **method weights** the composite uses, and the two document terms the platform has no fact for (preferred equity, intangibles). One active set; a replacement writes version 2 and version 1 stays readable; every assessment names the version it used. |
| `WI-0244` | The assumption routes and their refusals | Create and replace under `Valuation.Manage` (or the capability `D6` settles), read under `Opportunity.Read`. Refusals: probabilities not summing to 1 within tolerance → **400 naming the sum**; a missing parameter → **400 naming the parameter**; non-positive horizon, discount rate not strictly above terminal growth, probability outside (0, 1] → **400 with its own reason**. |
| `WI-0261` | The peer set the analyst names, recorded with its source and its caveat | The peers a valuation compares against are recorded with who chose them, why, and the caveat the workbook states (business mix, size, listing). Not inferred from the sector. |

## What already exists (do not rebuild)

* `ValuationAggregateCalculator` / `ValuationDerivations` / `ValuationCoverage` — the derived facts, `WAVE-4.1`/`4.2`.
* `ValuationInputService` (16 input rows, derived market cap/EV/EBITDA, the ADR ratio, the dividend row) and its two
  routes (`/api/opportunities/{id}/valuation/{inputs,cohort}`).
* `FinancialPeriod`'s seven nullable facts (`DEC-174`) and the SEC reader that fills them, including IFRS names, the
  traded-currency rule and the `dei` cover-page share count.
* The `MoifWeightSet` posture (`DEC-115`) — copy its shape: immutable rows, supersede-never-edit, author + instant + reason.
* The registry/audit patterns of `WAVE-4.15`/`4.17` if a table is needed: `TickerGroupService` and `PanelRegistryService`
  are recent, small, and each was proved live.

## Binding constraints

* **No defaults and no inference** (`D6`). A blank parameter is a refusal, never a zero. The platform must never invent a
  discount rate, a growth rate or a weight.
* **No recommendation language, no price target, no orders.** A valuation is arithmetic over authored inputs.
* **Weights must sum to 1** (the sample workbook: 0.4/0.4/0.2 for most, 0.7/0/0.3 for PSA) — a set that does not sum to 1 is
  refused, naming the sum.
* **The version is part of the answer**: an assessment that used set v2 must say so, or the number cannot be audited.
* Migration count is **13** today; a new one is **14** and must be applied to the host instance **and** the hosted store.

## First three moves

1. Read `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §4 (input inventory, §4.1 the measured table) and §5
   (schema additions) — that is the design record this wave implements.
2. Write `DEC-179` for the assumption aggregate: its columns, the versioning rule, the tolerance on probabilities, and where
   the method weights live (per set, not per method). Get it accepted before the migration.
3. Build `WI-0243` only: the entity, its configuration, the migration, the service's create/replace with the four refusals,
   and unit facts per refusal. Then stop, commit, and prove it live before `WI-0244`.

## Verified commands

```pwsh
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.86
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Invoke-HostedSmokeTest.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin
pwsh -File tools/Verify-SessionSeam.ps1
```

## Known traps (paid for in this stage)

* **`dotnet ef` with `--no-build` uses the Debug output**, so after editing the model and building only Release it reports
  *pending model changes* that are not pending. Build Debug, or drop `--no-build`.
* **A scripted string replace can hit more than one wave**: a status line was written into both `WAVE-4.3` and `WAVE-4.17`.
  Re-read the section after any bulk edit, and prefer the `edit` tool with a unique anchor.
* **`atMost` without `atLeast`** in a render assertion defaults `atLeast` to 1, so an "absent" assertion fails on the correct
  result. Always write both.
* **An administrator cannot prove the panel gate**: a draft looks the same as a promoted panel to them. Prove gating with a
  non-administrator identity.
* **The scheduler spends the developer allowance** before an operator can act; probe with `Refresh__Subscription=Professional`.
* A Razor attribute with nested double quotes must use **single-quoted** attributes.

## Definition of Done

Every item `DONE` with evidence in `backlog-index.md`; a validation section with the refusals proved as numbers; migration
applied on both stores with the count recorded; unit and integration suites green; the four gates (build, suites, smoke,
render) recorded; `current-handoff.md` and a history row updated; `Verify-SessionSeam.ps1` exit 0; and the composite
(`WAVE-4.5`) unblocked because a set exists to compute with.
