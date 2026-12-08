# Wave Handoff Record · `WAVE-3.51` — Fill the Record, Then Assess

**Session**: `Stage-3-Wave-3.51` · **Date**: 2026-12-08 · **Status**: `DONE`

## The question

The lead: a tracked ticker (AMZN) shows no event data, the multi-factor radar reports nothing, and other areas are empty — *"what is needed to
make like a refresh to seek for data that may still be missing?"*

## What was actually wrong

1. **AMZN held nothing**: 0 bars, no statements, no segments, no news, no filings. It had been onboarded and never filled.
2. **Nothing filled it in one act**: the record needed *Refresh this ticker*, then *Backfill history*, then *Re-capture filings*.
3. **The radar reads a recorded assessment**, and none had been recorded for AMZN: `/metrics` returned zeros with `latestAssessment: null`.
   The live scorecard (`/metrics/dimensions`) could compute 3 of 7 dimensions, but the page reads the stored score.
4. **The budget refused everything**: the Developer tier allows 100 calls a month and 253 were recorded.

## What changed

- **`POST /api/opportunities/{id}/fill?years=N`** (`Opportunity.Update`) — one action that runs the refresh, the history backfill and the
  filing capture through the existing services and returns a **step report** (rows and refusals per step). **Fill the record** on the detail
  page.
- **Run assessment** on the dashboard (`Analytics.Execute`), offered whether or not an aggregate exists, which posts the assessment and reloads
  the metrics — so the radar reports.
- Image `piq/webapi:3.3.68`.

## Probe (live, AMZN)

| Step | Result |
| :--- | :--- |
| Fill (before this wave, through the three existing acts) | profile 1, snapshot **refused** (Yahoo 429), bars 2, statements **75**, segments **3**, news **20**, backfill **1 173**, filings **87** |
| `POST …/fill?years=5` on the now-filled record | three steps, **0** rows each — idempotent, and the snapshot refusal named |
| `POST …/metrics/assessments` | **opportunity 47.33**, risk **100**, confidence **55**, predictability **18.9**, **3 of 7** dimensions, fingerprint `4abb9908…` |
| `/metrics` afterwards | the same scores with `latestAssessment` set — the radar has something to show |
| Tier | taken under Professional for the probe; the free default restored afterwards |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **819 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 130 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 124 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 96 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.68`, `sha256:5702200f…` |

## Residual

- **The free-tier budget gates a fill** until 2027-01-01; a development host may set `REFRESH_SUBSCRIPTION=Professional` (500 calls/month).
- **The snapshot is refused upstream** (Yahoo 429) on this host; the record is still usable from statements, bars and news.
- **A fill is not an assessment**: the radar reports the recorded score, and the page offers the act that records it.
- **Build marker `3.3.68`** — reload once and compare Settings → About.
- **Nothing else is open.**
