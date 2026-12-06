# WAVE-3.40 Kickoff · The Per-Opportunity Catalog Viewer

*Seed for the next session: `Session: Stage-3-Wave-3.40` (the session chooses its own name with its own decision)*
*Prepared 2026-12-06, after `WAVE-3.39` closed · entry work item `WI-0220` (last allocated: `WI-0219`) · **the lead asked for it**
("then do 2 and 3") but it still needs its decision*

```
Session: Stage-3-Wave-3.40        single wave
wave range   WAVE-3.40
item range   WI-0220 … WI-0220
seed         docs/handoff/Wave-3-40-Kickoff.md
state        PROPOSED — needs `DEC-164` drafted and accepted before code
next item    DEC-164 (catalog viewer), then WI-0220 — "Sources & artifacts" on the opportunity detail page
```

## Why it is small and what blocks it

`IContentCatalog` already stores, reads (streams), exists-checks and purges artifacts, and `ContentArtifactInfo` carries everything a
browser shows: opportunity, category, file name, content type, **size**, **sha256**, catalog path, container. What it does **not** have is
**enumeration** — no list-by-opportunity. That is the decision `DEC-164` must take:

- **(a)** add `ListAsync(opportunityId)` to the catalog contract (source of truth, needs the Edam provider to support a query); or
- **(b)** project from what ingestion already recorded (`KnowledgeArtifact` / `ConnectorIngestionRuns`) for the list, and stream bytes with
  `OpenReadAsync`.

The seed's recommendation is **(b) first, (a) when the catalog can enumerate cheaply**: a viewer that lists what the platform wrote down
today beats one that waits for the perfect query.

## Scope of the wave

- `GET /api/opportunities/{id}/artifacts` under `Opportunity.Read`: the list (provider, dataset, category, file name, content type, size,
  short sha256, retrieved at), newest first, paged.
- `GET /api/opportunities/{id}/artifacts/{fileName}` (or by artifact id): the bytes, with `Content-Disposition` and the recorded content
  type — **never** rendered as HTML in the platform's origin.
- A "Sources & artifacts" panel on the opportunity detail page (collapsible like every panel, `DEC-163`), with category/provider filters
  and a download action.
- Tests: unit for the list projection and the route binding, integration for 401/403/404 and an empty list, render for the panel.

## Binding constraints

- **Serve, do not inject**: bytes go out as a download or a text preview under a size cap; no HTML rendering, no inline script.
- **Capability**: `Opportunity.Read` for an opportunity's own artifacts. No delete in this wave.
- **Legal**: artifacts are the vendor's content under the recorded terms version (`ProviderProvenance.TermsVersion`); the viewer shows the
  provenance, not a copy.
- **No new table, package or capability**; one list contract (option a or b) and one page.

## Verified commands

`dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false`; `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit`;
`pwsh -File tools/Run-PiqTests.ps1 -Suite Integration`; `pwsh -File tools/Build-PiqImage.ps1`;
`pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm|admin`; `pwsh -File tools/Verify-SessionSeam.ps1`.

## Definition of Done

The gates as numbers, a section in `docs/validation/validation-index.md` (or a closure record), `current-handoff.md` updated, a history
row, and the seam at **7 checks, exit 0** — the same definition every wave has used.

## First three moves

1. Draft `DEC-164` (enumeration source, the two routes, the serve-not-inject rule, the capability) and have the lead accept it.
2. Implement the list projection + the two routes; prove the refusals in the integration suite.
3. Add the panel to the detail page (collapsible), run the render checks and the host probe, then close.
