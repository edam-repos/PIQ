# Wave Handoff Record · `WAVE-4.13` — Only What Exists

**Session**: `Session: Stage-4-Wave-4.13` · **Date**: 2026-12-13 · **Status**: `DONE`

## The direction

The lead: *"users want to see symbols that exist and are useful nothing else, don't ever show those anywhere."*

## Scope

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0265` | The visibility predicate: one rule, every read that lists or addresses an opportunity | `DONE` |
| `WI-0266` | The gates opt in, and no reader ever does | `DONE` |
| `WI-0267` | The junk row leaves, and the boundary stops minting one | `DONE` |
| `WI-0279` | The render check's subject is a visible ticker, not the fixture | `DONE` |

## What changed

- **`OpportunityVisibility`** (Domain): one rule — the exchange resolved, the symbol no longer than a ticker may be, no
  space in it, not the platform fixture — in **two forms**, the expression the repository queries with and the method the
  by-id reads use, pinned to agree by a unit fact that runs both over eleven cases.
- **`OpportunityQueryFilter.IncludeHidden`** (default `false`), applied in the one place `QueryAsync` and `CountAsync`
  share; the by-id reads take the same flag and answer **404** with the reason, so hiding the list does not leave a row
  reachable by link.
- **`includeHidden`** is the gates' only way in: the list and the detail route accept it, and both gate tools pass it.
- **`CanonicalIngestionService.RequireSymbol`** replaced the `"unknown"` fallback: a payload that names no security is
  refused with its reason and writes nothing, and a padded symbol is trimmed.
- **`UNKNOWN` purged** through the audited administrator route: 60 search documents, 8 catalog artifacts, 7 → 6 rows.
- **The render gate's subject is a visible ticker**: it resolves from `?take=1`, the seed script seeds that subject's bars,
  attribution and contracts, and the workbench thesis is given its assumption when the subject's thesis carries none.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **894 / 0** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **204 / 0** |
| `pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.77` | id `sha256:ef6458b3…`, **158 482 735 B** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, including the fixture read with `includeHidden` |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 132 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 / 126** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (analyst) | **18 / 97** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks**, exit 0 |

`compose.hosted.yaml` now pins `piq/webapi:3.3.77`.

## Residual (reported, not changed)

- **Rows recorded before the rule are hidden**, including any that were never securities. The junk row is gone; the
  fixture stays for the gates and is never shown.
- **The rule exists twice** by necessity (EF cannot run a method in a query); the agreement fact is what keeps it one rule,
  and a future clause must be added to both.
- **The harness keeps one visible opportunity** (`PIQAMBIENT`) for suites that read the list ambiently, and three suites
  that do not test visibility ask for hidden rows.
- **The seed script defaults to `AAPL`** — the first ticker the hosted list returns. A store whose first ticker changes
  needs `-Symbol`, and the runbook says so.

## Next

`WAVE-4.14` — *The Space Between Controls* (`WI-0268`, `WI-0269`): the audit already found the cause — `.piq-actions` is
used twice and defined in no rule, so every control cluster inherits whatever gap its parent happens to carry.
