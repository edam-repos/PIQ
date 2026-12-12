# Wave Handoff Record · `WAVE-3.53` — The Plan Before the Button

**Session**: `Stage-3-Wave-3.53` · **Date**: 2026-12-12 · **Status**: `DONE`

## The direction

The lead: *"you suggested: show the plan on the detail page before the button is pressed … work on this."*

## What changed

- **Detail page** (`OpportunityDetail.razor`): reads `GET /api/opportunities/{id}/fill/plan` with the record and again when the history span
  changes, then renders a **Fill plan** block — planned calls, the tier's remaining calls, the renewal, and every step as *runs (N calls)*,
  *already current*, or *deferred — reason*. It carries `data-action="fill-plan"` and `data-piq-plan-cost`; a failed read shows the problem
  rather than an empty block.
- **Plan messages**: a deferred step now names the **binding renewal date** in every step (the refresh step previously said "the window
  boundary").
- **Security remediation** (`DEC-170`, lead-approved): the .NET 10 family moved to **10.0.16** (clears the transitive
  `Microsoft.Extensions.Validation` advisory) and `Microsoft.Bcl.Cryptography` pinned at **10.0.16** in WebAPI and both test projects (clears
  the second advisory). The audit gate and `TreatWarningsAsErrors` stay on.
- Image `piq/webapi:3.3.73`.

## Probe

AMZN (free tier, 0 remaining): **planned 0** · refresh **deferred — "renews at 2027-01-01"** · filings **already current** · history
**already current** (1 175 sessions ≥ 5 years).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **822 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 131 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 125 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 96 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.73`, `sha256:b9ba301b…` |

## Notes and residual

- **The hosted stores had been recreated** since the previous session: the smoke and render fixtures were re-seeded before the gates
  (`tools/Invoke-HostedSmokeTest.ps1`, then `tools/Seed-RenderFixture.ps1`).
- **A self-inflicted slip, recovered**: two project files were briefly truncated by a PowerShell array write and restored from `git checkout`
  before any commit; no record was lost.
- **The plan is a page snapshot**; the fill re-plans server-side, so the act never relies on the stale copy.
- **Build marker `3.3.73`** — reload once and compare Settings → About.
- **Nothing else is open.**
