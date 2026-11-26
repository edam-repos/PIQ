# After `WAVE-3.3` — the decision that opens the next session

*Prepared 2026-11-26, when `Session: Stage-3-Wave-3.3` closed · **not a session and not an authorization**.*

`WAVE-3.3` was the last wave the backlog's **defined** roadmap held: Stage 1, Stage 2 and Stage 3 (`WAVE-3.1`–`WAVE-3.3`,
`EPIC-301`–`EPIC-303`) are all closed, there is no Stage 4, and nothing is scheduled after the one wave added since —
`WAVE-3.4` (hosted-group operability, `DEC-125`), which is also `DONE`. So the next session cannot be seeded from the
roadmap the way every previous one was. It needs a **Level-1 decision** first, recorded as a `DEC-` entry exactly as
`DEC-110` opened `WAVE-3.1..3.2`, `DEC-117` opened `WAVE-3.3` and `DEC-125` opened `WAVE-3.4`. This document states the
options and what each one would need; it grants nothing.

## Where the platform stands today (measured 2026-11-26)

| Fact | Value |
| :--- | :--- |
| Release build | **0 warnings / 0 errors** |
| Test suite | **639 unit + 146 integration, 0 failed** |
| Schema | **8 migrations**; the migration's own schema is **36 tables** (the host's 47 includes Hangfire's 11) |
| Container image | **`piq/webapi:3.3.0`**, **335 files** (103 API + 232 `wwwroot`), built from the repository |
| Hosted check | `/health` 200, tokenless 401, `/` 200, deep link 200, `/api/…` unmatched 404, analyst 403, pm read 200 — reproducible by one command (`tools/Start-HostedGroup.ps1`) |
| Client | **232 files**, served by the API from the same origin (`DEC-124`), no CDN (`DEC-083`) |
| Open items | `PROPOSED` list in `docs/backlog/backlog-index.md`; the newest are `WI-0158` … `WI-0160` |

## The options

### A. A new stage (`Stage 4`) — the roadmap is out of waves

`AGENTS.md` §7 requires a Wave to be the unit of one session, and the master table has no row to open. A new stage
means a new goal, named epics and a wave sequence written *before* the first session — a planning act, not a
delivery one. It needs the Level-1 direction that names the goal; the agent cannot invent a roadmap and then
authorize its own first wave (`AGENTS.md` §3, §4).

**What it would need to open:** a stated business goal, `EPIC-4xx` allocation, a wave split with one-session sizes,
and a recorded `DEC-` naming the stage and its first wave.

### B. A `-Refinement` session over a closed wave

`AGENTS.md` §7's re-entry form: a new session that refines a delivered wave without reopening it. The clearest
candidates:

| Candidate | What a refinement would do | Prerequisite |
| :--- | :--- | :--- |
| `WAVE-3.3-Refinement` | take the cloud arm now declined: target, registry, tenant, secret store | `WI-0158`, a subscription and `az`, and the `DEC-096`-shaped records |
| `WAVE-1.6-Refinement` | the component-system question (`WI-0114`) and the screens it unblocks | an approval or a decision that the hand-written arm is the standard |
| `WAVE-2.3-Refinement` | bulk historical EOD ingestion (`WI-0136`) so a model has a real record | the provider quota decision |
| `WAVE-3.1-Refinement` | a second model target or family, or the `ML.NET` package (`WI-0149`) | the package sign-off and a larger record |

**What it would need to open:** the wave it refines, the item block it will allocate (from `WI-0161`), and a `DEC-`
naming the refinement session.

### C. Carry-over items, one at a time

Several `PROPOSED` items are small enough to be a wave of one or two: `WI-0127` (the test host's scheduler override),
`WI-0097` (the deployed client's application credential), `WI-0042` (per-service managed identities), `WI-0159`
(serving the client from the hosted host), `WI-0160` (one scheduler across replicas). Each is a session whose
wave section would be added to the backlog when it opens — the backlog's own format allows a wave with one item.

**What it would need to open:** a chosen item, a wave id (or a `-Refinement` id) to host it, and the `DEC-` that
authorizes it.

### D. Stop here

The platform is in a coherent, tested state: no half-finished wave, a clean tree, a green suite and a container
that runs. If nothing above is urgent, the honest option is to record that Stage 3 is complete and leave the
carry-overs `PROPOSED` until something demands them. That is a decision too, and it takes one line in the
decisions log.

## The rule that still binds

Whichever option is chosen, the next session opens from **documents**, not from this conversation: `AGENTS.md`,
`docs/project-specifications.md`, the target wave's backlog section and a kickoff brief (or, for a wave whose
backlog section is already complete, the statement that it is sufficient). One Wave, one session; a session that
opens itself is an agent authorizing its own scope, which `AGENTS.md` §3 and §4 reserve for a person.
