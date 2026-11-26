# Wave Handoff Record · `WAVE-3.5` — Programme Close

**Session**: `Stage-3-Wave-3.5` (single wave) · **Date**: 2026-11-26 · **Status**: `DONE` — **the programme is closed**

## Scope

The three stages were delivered and the repository still had no document saying what the programme accepts and what it
defers: `README.md` described Stage 1 as the delivery state and offered a test command `DEC-050` records as unusable,
the backlog carried a `2026-11-14` resume point that was thirty waves stale, the schema figures in older validation
sections disagreed with the database by one migration, and forty work items were open with no register. `DEC-126`
records the lead's direction: close on the delivered scope and turn the remainder into a **deferral register with
triggers**.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0107` | The README's delivery state and test command predate the waves | `DONE` |
| `WI-0108` | The migration count is one behind the database | `DONE` |
| `WI-0167` | The programme close record and the current PIN | `DONE` |

## What changed (documents only — no code, no schema, no container)

- **`README.md`** — rewritten: delivery state names `WAVE-3.5` and points at the handoff and the close record instead of
  enumerating waves (the drift `WI-0107` recorded); getting-started runs `tools/Run-PiqTests.ps1` with the Debug-build
  prerequisite; the prerequisites pin SDK 11.0.100 and name the sibling Edam clone; new sections for the hosted group,
  a real repository map, and **"what is deliberately not here"** — no cloud deployment, no browser-usable credential,
  no market data, an idle agent layer, a read-only client, no CI.
- **`docs/validation/validation-index.md`** — a *Counting conventions* section at the top: the two schema figures, the
  commands that produce them, the date the eighth migration landed, and the current baseline (**47 / 8** scheduled,
  **36 / 8** freshly migrated). The historical sections stay as written — they are evidence, not a live count.
- **`docs/handoff/Programme-Close.md`** — the hand-over record: delivered scope by stage, the reproducible commands,
  the **40** deferred items in six themes each with a trigger, the accepted risks and where each is contained, and the
  three candidate tracks for a next session.
- **`docs/backlog/backlog-index.md`** — `WI-0107`, `WI-0108` and `WI-0167` closed with evidence; the `WAVE-3.5` section
  with its master-table row; the session row; the traceability line; and the **PIN replaced** with a 2026-11-26
  programme-close point that keeps the two `WAVE-1.8` residuals as history.
- **`DEC-126`** — the close decision, the deferral rule and the next tracks.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** (no code changed this wave) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| README claims | every command in it was run in this session or the one before; every figure matches the newest validation section |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.5`.

## Residual

Nothing is left unrecorded: the 40 open items are in `Programme-Close.md` §3 with their triggers, and the accepted risks
in §4. The wave changed no code, so no product behaviour changed.

## Next

**The programme is closed.** A next session needs its own Level-1 decision (`DEC-126` §5): the three tracks in the order
this record recommends are deployability and browser identity (`WI-0158`, `WI-0097`), real data (`WI-0136`, with
`WI-0071`/`WI-0072`), and the agent runtime (`WI-0092`, `WI-0095`, `WI-0091`, `DEC-046`).
