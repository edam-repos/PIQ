# Wave Handoff Record · `WAVE-1.10` — Read Streaming & Edam Test Host

**Session**: `Stage-1-Wave-1.10` · **Date**: 2026-11-14 · **Status**: `DONE`

## Scope

Two residuals carried out of `WAVE-1.9` (`PIN-002`): MS-SQL artifact reads still buffered the whole payload, and
`Edam.Data.Catalog.Tests` could not run at all, so the `DEC-014` provider edits had no upstream regression signal.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0056` | Stream MS-SQL reads (`SequentialAccess` + `GetStream`) | `DONE` |
| `WI-0057` | Make the Edam catalog suite runnable | `DONE` |
| `WI-0058` | Fix the defects the suite exposed | `DONE` |

## What changed

- **`MsSqlContentStream`** (new) — forward-only stream owning the `SqlDataReader`, `SqlCommand` and
  `SqlConnection`; `OpenReadAsync` opens with `CommandBehavior.SequentialAccess` and transfers ownership.
- **Test host** — the VSTest testhost aborts here in `DefaultEngineInvoker.Invoke`: it calls
  `ProcessHelper.SetExitCallback(parentProcessId)` → `Process.EnableRaisingEvents` → `OpenProcess` on the parent,
  which this environment refuses. The project now uses `MSTest` 4.0.2 with `EnableMSTestRunner` + `OutputType=Exe`
  (in-process Microsoft.Testing.Platform runner). Entry point: `dotnet run --project …` — `dotnet test` still
  aborts because it selects the VSTest testhost.
- **Suite defects** (all real, none environmental): nine fixtures created scratch directories straight under
  `Path.GetTempPath()`, which this environment refuses for the test process → `TestPaths.NewDir` falls back to the
  output folder; two consumers cast the opened stream to `MemoryStream`, which streaming reads invalidated
  → they now copy the stream; `ParseTarget("unknown")` returned `Unknown` because `Enum.TryParse` matches enum
  member names before the alias switch runs → guarded, restored the documented `PostgreSql` default.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **101 passed** (76 unit + 25 integration), 0 failed, 0 skipped |
| `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` | **12 total, 12 passed, 0 failed** |

Evidence detail lives in `docs/validation/validation-index.md` (`WAVE-1.10`); the provider-edit rule and file list in
`DEC-014`.

## Correction carried into the record

The first pass of this wave reported 10 Edam failures and attributed 9 to a sandbox temp-ACL restriction. A probe
project creating directories under both `%TEMP%` and its own output folder — via `dotnet test` and via the
in-process runner — succeeded, disproving that reading. They were genuine test-infrastructure defects and were
fixed. Recorded so the wrong hypothesis does not survive in the audit trail.

## Risks / follow-ups

- `DEC-014` now covers **eight** files in `../Edam`; the working tree there was already dirty before this wave, so
  a future Edam upgrade must re-apply or upstream these edits rather than merge blindly.
- `dotnet test` on that Edam project remains unusable in this environment by design (VSTest host); CI elsewhere
  will run it normally with `dotnet test`.
- `PIN-001` (catalog deletion) and `PIN-002` (streaming) are both closed; no pin remains open.

## Next

`WAVE-1.2` — connectors and normalisation, per `backlog-index.md`.
