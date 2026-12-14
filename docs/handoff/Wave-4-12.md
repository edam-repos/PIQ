# Wave Record · `WAVE-4.12` — The Workbook

**Session**: `Stage-4-Wave-4.12` (2026-12-14, `WI-0264`) · **Status**: `DONE` · **Tier**: **`P3` export** — no package, no
migration · **Path taken**: **CSV**, the one `D12` accepts

## The wave

A reader who wants the numbers in a spreadsheet gets the recorded assessment in the sample workbook's **six sections** — summary,
inputs, peers, scenarios, calculations, sources — from what the platform recorded, traceable row by row. The decision (`D12`)
says the runtime gains no spreadsheet package until one is approved, so the export is comma-separated text the reader assembles.

## What exists now

| Piece | What it does, and what it refuses |
| :--- | :--- |
| `GET /api/opportunities/{id}/valuation/export` (`Opportunity.Read`) | Serves `text/csv` with the six sections, named after the ticker and the assessment's instant. **409** naming the absence when no assessment is recorded; **404** for an unknown ticker; **401** anonymous |
| `ValuationWorkbookService` | Assembles the rows from the recorded assessment, the current set (with its peers and scenarios), the inputs read and the external figure. A set whose weights or probabilities do not sum to 1 is **refused with both sums named** |
| `ValuationWorkbookCsv` | The writer: one header, the fixed section order, invariant formatting and RFC 4180 quoting — the same rows produce the same bytes |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1087 → 1090** passed / 0 failed (3 CSV facts) |
| Integration | **248 passed / 0 failed** (the export's sections, its second-call identity and the 409) |
| Render | **admin 24/175**, **analyst 22/124** (not re-run: no page changed) |
| Smoke | **14 claims**, exit 0, on image `piq/webapi:3.4.1` |
| Migration | **none** — 16 / 55 tables on both stores |
| Image | **`piq/webapi:3.4.1`**, id `sha256:f2dd8c5e…`, **159 162 065 B**; pin bumped and the container recreated |

## Residual

* **One CSV, six sections in one sheet.** The reader filters on the `Section` column; six files would be a packaging decision.
* **No client download control.** The route is the export; a browser button is a surface item the wave did not need.
* **The pattern is not in the workbook.** It is not a valuation input, and the Sources section says as much.

## Next

`Session: Stage-4-Wave-4.14` — `WAVE-4.14`, `WI-0269` (apply the control-spacing rule everywhere and assert the geometry).
