# Wave Handoff Record · `WAVE-3.4` — Hosted-Group Operability

**Session**: `Stage-3-Wave-3.4` (single wave) · **Date**: 2026-11-26 · **Status**: `DONE`

## Scope

The hosted group is a **second compose project** on purpose: `down -v` on it destroys only the disposable fixture volume,
never the development volumes that hold the search index, the catalog and the broker's queues. That shape cost two
things — a start command whose order a reader had to know, and a dependency it **borrowed** from the development group
without saying so in the artefact.

`DEC-125` records the human lead's decision: keep the topology, remove the friction, and write down the trigger that
would justify self-containment. A second touch on the closed `WAVE-3.3` cannot be a second `-Refinement` session
(`AGENTS.md` §7's re-entry forms and the seam's one-refinement-per-wave check), so the work is a wave of its own.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0165` | One command brings the hosted group up in the only order that works | `DONE` |
| `WI-0166` | The host says which backing services it is bound to | `DONE` |

## What changed

- **`tools/Start-HostedGroup.ps1`** — development group and its healthchecks → the PostgreSQL `tsvector` schema when the
  volume lacks it → the image through `tools/Build-PiqImage.ps1` → the system of record → the repository's migrations →
  the API and `/health` → the nine-claim check. Idempotent, `-SkipSmoke` for a deliberate partial start, and every
  failure names its step.
- **`src/PIQ.WebAPI/Configuration/BackingServiceSummary.cs`** — reads **only** the host and database keys of a connection
  string, so a startup line can name the bindings without any possibility of printing a credential.
- **`src/PIQ.WebAPI/Program.cs`** — one startup line naming the system of record, search, catalog and agent bus
  (host/database only).
- **`tests/PIQ.UnitTests/Configuration/BackingServiceSummaryTests.cs`** — **4 unit facts**: the SQL shape, the PostgreSQL
  shape, an absent value reads `?`, an absent string reads `(not configured)`, and the password never appears.
- **`docs/architecture/PIQ-04-Container-Environment.md`** — §8.1 begins with the one command (the pieces kept below it);
  §8.8 states what the group borrows and the three triggers that would make it self-contained.
- **Records** — `DEC-125`, the `WAVE-3.4` backlog section with its master-table row, the session row, the traceability
  line, this closure and the validation section; the "no `WAVE-3.4`" statements are corrected where they appear.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** (639 + 4) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Start-HostedGroup.ps1` after `docker compose -f compose.hosted.yaml down -v` | **8 migrations applied**, `/health` **200**, seed `seeded`, **9 claims held**, exit **0** — and the development volumes survived |
| `pwsh -File tools/Start-HostedGroup.ps1` again | `No migrations were applied`, seed `present`, **9 claims held**, exit **0** |
| `docker logs piq-hosted-api` | `Backing services: system of record system-of-record,1433/PIQ_SystemOfRecord; search postgres/piq_digital_memory; catalog catalog-mssql,1433/PIQ_Catalog; agent bus rabbitmq at rabbitmq:5672` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.4`.

## Residual (reported, not changed)

- **The check still borrows** the development search, catalog and broker. Self-containment is declined with a written
  trigger (`DEC-125`, `PIQ-04` §8.8): CI runs the check without a developer group, a second machine must reproduce it
  without one, or the check carries data that must not mix.
- **The command is a workstation command.** It needs Docker, the .NET SDK and the `dotnet-ef` global tool (10.0.11
  here); there is no CI to run it in.
- **The image is still local, unhardened and unpushed**, and `WI-0158` (cloud arm) and `WI-0160` (one scheduler across
  replicas) remain `PROPOSED`. `WI-0097` (a deployed browser's application credential) is still open.
- **No topology, route, migration, package or client file changed.** The new code is one pure helper, one log line and
  one script.

## Next

No further wave is defined. The next session needs a **Level-1 decision**: a new stage, another wave or `-Refinement`,
or one of the carry-overs. `docs/handoff/Post-Stage-3-Decision.md` states the options and what each would need.
