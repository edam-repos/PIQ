# Wave Handoff Record · `WAVE-3.49` — An Entry a Reader Can Use

**Session**: `Stage-3-Wave-3.49` (presentation + enrichment) · **Date**: 2026-12-07 · **Status**: `DONE`

## The report

The lead, on the event timeline entry

> `8-K filed 2026-11-05` — *"SEC EDGAR filing 8-K (8-K) received 2026-11-05; accession 0001193125-26-448357; primary document
> d177209d8k.htm. Classified Unclassified. Recorded by sec-edgar."*

> *"this is not that informative … any entry that is added needs to be enriched and make it practical for the reader with useful practical
> info. go"*

## What was wrong

Raw identifiers as prose; the form named twice; the date three times at a midnight that never existed; a placeholder ("Unclassified")
printed as a finding; and no statement of what the form means or why it was filed.

## What changed

- **`SecFilingVocabulary`** (Domain) — forms and 8-K items in plain English (8-K current report, 2.02 results of operations, 5.02 officers,
  9.01 exhibits, …).
- **`SecEdgarPayloadReader`** — reads the filing's **`items`**, composes a human title and sentence, and records `form`, `formLabel`,
  `items`, `accession`, `primaryDocument`, `company` and `filingUrl` in the search document metadata.
- **`PiqTimeline`** — every entry is composed for a reader: headline, sentence, chips, impact, details, link. Rows recorded **before** this
  change are read from their stored text (the exact MSFT 8-K is pinned), so the lead's entry improves without re-ingestion. An unmeasured
  impact reads **"Impact not yet measured."**; a date-only fact no longer shows `00:00`.
- **`PiqEventTimeline`** — chips, impact line, **Open the filing on SEC** link, and a **Filing details** disclosure with the accession and
  document.
- **Image** `piq/webapi:3.3.64`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **811 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 127 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 121 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 95 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.64`, `sha256:bf8a636d…` |

The live store holds **85** recorded events for MSFT; the 8-K the lead quoted is one of them and is composed by the pinned unit fact using that
exact payload.

## Residual

- **Old rows carry no items and no filing URL** — the entry says "items were not recorded in this capture" and omits the link; a fresh
  capture (EOD indexing) records both.
- **No reaction is computed here**: the timeline reports what the record says; measuring the price reaction stays with the impact calculator.
- **Build marker `3.3.64`** — reload once and compare Settings → About.
- **Nothing else is open.**
