# Wave Handoff Record · `WAVE-3.50` — The Filing Subject and the Market Answer

**Session**: `Stage-3-Wave-3.50` · **Date**: 2026-12-07 · **Status**: `DONE`

## The direction

The lead: *"work on a, and b"* — (a) a fresh capture so existing rows gain items and SEC links, and (b) the event reaction line.

## What changed

**`WI-0231` — re-capture and address.**
- `POST /api/opportunities/{id}/refresh/filings` (`Opportunity.Update`) re-reads the last 90 days through the provider-agnostic path and the
  single ingestion hand; the answer names rows written and any refusal, including the refresh budget's own.
- **Re-capture filings** on the detail page, beside *Refresh this ticker*.
- The filing summary now names the filer, the form's meaning, the **items** it covers, and the filing's **SEC address**, so the timeline can
  offer the link from the payload it already receives.

**`WI-0232` — the reaction.**
- `PiqEventReactions.TryCompute` (client, pure): the first session strictly after the event, the change from the last close before it, and
  that session's volume against the previous twenty; `null` when the series cannot answer.
- The entry's impact line becomes `Next session: −0.99% · volume 1.07× the 20-session average (6 Nov 2026).`; the dashboard passes the bars
  it already holds.
- Two captures of the same filing (same date, same form) collapse to the richer entry.

## Probe (live, MSFT)

| Step | Result |
| :--- | :--- |
| `POST …/refresh/filings` under Developer | **refused**, with the budget's reason (100 calls/month, 251 recorded) |
| The same call under Professional | **85** filing rows written |
| The 2026-11-05 8-K | *"… covers 5.02 Departure or appointment of directors or officers"*, address `…/d177209d8k.htm` |
| The reaction | next session **2026-11-06**, **−0.99%**, volume **1.07×** the 20-session average (250 bars, baseline 20) |
| The tier afterwards | restored to the free default (`REFRESH_SUBSCRIPTION` unset) |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **817 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 127 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 122 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 95 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.66`, `sha256:3598d90d…` |

## Residual

- **Repeated captures write a new event row per payload version** (identity is the payload fingerprint): the store holds more filing rows
  than filings. The timeline collapses them; purging the superseded rows is a destructive act that needs its own decision.
- **The reaction is the first session's answer**, not a study: no benchmark adjustment, no window, no significance claim.
- **Build marker `3.3.66`** — reload once and compare Settings → About.
- **Nothing else is open.**
