# Delivery Templates

Shapes for the artifacts `AGENTS.md` requires. Copy a template, fill it, and delete the guidance. Every template
below matches what already exists in this repository — the point is consistency, not ceremony. A section with nothing
true to say is omitted, never filled with filler.

---

## 1. Work Item (`docs/backlog/backlog-index.md`)

```markdown
### `WI-0000` — <short imperative title>

* *Description*: <what is wrong or missing today, and the evidence that it matters. One paragraph.>
* *Acceptance Criteria*: <observable outcomes. What a reviewer can check, not what the author intends.>
* *Status*: `PROPOSED` | `ANALYZED` | `READY` | `IN PROGRESS` | `VALIDATED` | `DONE` | `CANCELLED`
* *Evidence*: <commands run with their results, files changed, tests added. Numbers, not adjectives.>
```

Rules learned the hard way:

* Acceptance criteria state *behaviour*, never implementation ("purge removes leaves on both targets", not "call
  DeleteItem").
* Evidence quotes a real command and its result. If a claim was corrected later, say so in the record — do not quietly
  rewrite history (`WAVE-1.10` and the `WAVE-1.9` purge note both carry corrections for this reason).
* `DONE` requires the Definition of Done in `AGENTS.md` §9: clean build, tests green, traceability, handoff updated.

---

## 2. Wave section (`docs/backlog/backlog-index.md`)

```markdown
### Wave 1.n: <Wave name> (`WAVE-1.n`)

*Session Context*: `Session: Stage-1-Wave-1.n`
*Focus*: <one sentence: the boundary of this session>.

*Wave Status*: `DONE` — `WI-00xx`…`WI-00yy` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-00xx` | `P1` | <title> | `DONE` |

<one `### WI` block per item, template 1>
```

A wave is closed in the same revision that records its last item. Re-opening a closed wave is not allowed
(`AGENTS.md` §7); refinement means a new wave or a `-Refinement` session with a new item.

---

## 3. Wave Handoff Record (`docs/handoff/Wave-1.n.md`)

```markdown
# Wave Handoff Record · `WAVE-1.n` — <Wave name>

**Session**: `Stage-1-Wave-1.n` · **Date**: YYYY-MM-DD · **Status**: `DONE`

## Scope
<why this wave existed; the constraint that forced it>

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-00xx` | <title> | `DONE` |

## What changed
- <behaviour change, with the file or component that now owns it>

## Validation
| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | 0 warnings, 0 errors |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` / `-Suite Integration` | N passed (a unit + b integration) — `dotnet test` cannot start the VSTest host here (`WI-0073`, `DEC-050`) |

## Residual (reported, not changed)
<what was deliberately left, and what sign-off it would need>

## Next
<the next wave and its entry work item, in a new session>
```

The residual section is mandatory when anything was deferred. Silence reads as "nothing was left", which is almost
never true.

---

## 4. Validation record (`docs/validation/validation-index.md`)

```markdown
## WAVE-1.n · `WI-00xx`, `WI-00yy` (validated YYYY-MM-DD)

| Claim | Evidence |
| :--- | :--- |
| <acceptance criterion, restated as a claim> | <test name, command + result, or live check> |

**Correction recorded.** <only when an earlier claim in this file was wrong: what was claimed, what was true, what
was fixed. Corrections are additive — the original text stays visible.>
```

Claims map one-to-one to acceptance criteria. "It works" is not evidence; a named test or a quoted command output is.

---

## 5. Decision record (`docs/handoff/decisions-log.md`)

```markdown
### DEC-0nn — <decision as a sentence>

*Date*: YYYY-MM-DD · *Status*: Accepted | Superseded by DEC-0nn | Proposed

**Context.** <the constraint or conflict that forced a choice>

**Decision.** <what will be done, in the present tense>

**Rationale.** <why this option over the alternatives that were actually available>

**Consequences.** <what becomes harder, what must be re-applied, what a future reader must not undo by accident>
```

Decisions that change security, credentials, schema or the technology baseline require explicit human sign-off
(`AGENTS.md` §4) and are recorded here before the code changes.

---

## 6. Current-handoff header (`docs/handoff/current-handoff.md`)

```markdown
| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.n` — or the range, `Session: Stage-1-Wave-1.n..1.m` |
| **Wave range covered** | `WAVE-1.n` (single wave) · or `WAVE-1.n` … `WAVE-1.m` (n grouped waves, grouped because …) |
| **Work-item range** | `WI-00xx` … `WI-00yy` |
| **Stage / Wave** | Stage 1 · `WAVE-1.n` — <Wave name> |
| **Wave status** | `DONE` — `WI-00xx` complete; which waves are closed and which are ahead |
| **Last updated** | YYYY-MM-DD |
| **Completed in this session** | <waves and work items, in order> |
| **Next work item** | `WI-00xx` — <title>, in a **new** session (`Session: Stage-1-Wave-1.m`), range `WAVE-1.m`, items `WI-00xx`…`WI-00yy` |
```

The three range fields are not decoration: a reader must be able to tell whether this session covered one wave or
five without reading the history. State the same triple — session id, wave range, work-item range — whenever you
answer "what is next".

`current-handoff.md` is session state, not onboarding: setup instructions belong in the root `README.md`, decisions in
the decisions log, and evidence in the validation index.

---

## 7. Risk row (`docs/handoff/current-handoff.md` §6, `docs/risks-and-dependencies.md` when it exists)

```markdown
| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| <condition that is true today> | <what breaks or stays unverified> | <the control, decision or test that contains it> |
```

A risk is not an action item. If nobody is going to act on it, say what makes it survivable and cite the decision that
accepted it.

---

## 8. Kickoff brief (`docs/handoff/Wave-<stage>-<wave>-Kickoff.md`)

Written by the wave that *precedes* the work, for a session that has none of the author's context. Ten sections,
in this order; delete one only if it is genuinely empty, and say why.

```markdown
# WAVE-<x.y> Kickoff · <wave title>

*Seed document for a **new session**: `Session: Stage-<X>-Wave-<x.y>`*
*Prepared <date> · entry work item `WI-<id>` · nothing here is a new requirement — it is what reading the backlog,
the architecture and the code produced, so the next session does not have to repeat it.*

## 1. Open the session like this        ← load order: AGENTS.md, specs, wave section, architecture, this file
## 2. Scope                             ← table: WI | status | intent; plus explicit "out of scope, already logged"
## 3. What already exists — do not rebuild it   ← capability | where | state; and the code conventions to follow
## 4. Design constraints that bind this wave    ← numbered, each traceable to a document or a decision
## 5. Configuration & secrets this wave will add ← the pattern, never a value
## 6. Decisions to take at the start of the session ← what cannot be defaulted, and why
## 7. Environment & verified commands    ← only commands that have actually been run, with today's numbers
## 8. Traps that have already bitten     ← trap | what to do
## 9. Definition of Done for this wave   ← AGENTS.md §9 plus the wave-specific additions
## 10. First three moves                 ← ordered, smallest first, with the riskiest integration early
```

Rules: a kickoff brief states **facts, not intentions** — every "already exists" line is verified against the code,
every command has been run. It never carries a work item that the backlog does not already hold; if the reading
produced new work, that work is a `PROPOSED` item and the brief points at it.

---

## 9. Seam close checklist (`docs/handoff/current-handoff.md` §1–§2, `tools/Verify-SessionSeam.ps1`)

The mechanical floor. Run it before writing the handoff, not after:

```powershell
pwsh -File tools/Verify-SessionSeam.ps1   # must exit 0
```

| Check | What it protects |
| :--- | :--- |
| Required documents exist | The resume path itself |
| Documentation links resolve | A handoff that points at a moved file is worse than none |
| Session history is ordered and matches the handoff | One session, one row: no unrecorded work |
| Backlog wave sections and table rows agree | The roadmap table is the index to the detail |
| Closed waves have validation evidence | "DONE" without evidence is a claim, not a closure |
| Work-item statuses use the documented vocabulary | Status drift hides stale work |
| `.env` untracked, `.env.example` tracked | Secrets never enter history; the contract stays documented |

The script checks structure only. Judgement items it cannot see: is the kickoff brief *true*, is the evidence
*sufficient*, is the next entry item really `READY`. Those stay human work, and the checklist in `AGENTS.md` §7
names them so they are not forgotten.
