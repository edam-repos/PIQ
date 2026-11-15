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
| `dotnet test PIQ.slnx -c Debug` | N passed (a unit + b integration) |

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
| **Session** | `Session: Stage-1-Wave-1.n` |
| **Stage / Wave** | Stage 1 · `WAVE-1.n` — <Wave name> |
| **Wave status** | `DONE` — `WI-00xx` complete; which waves are closed and which are ahead |
| **Last updated** | YYYY-MM-DD |
| **Completed in this session** | <waves and work items, in order> |
| **Next work item** | `WI-00xx` — <title>, in a **new** session (`Session: Stage-1-Wave-1.m`) |
```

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
