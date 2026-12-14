# Stage 5 — Planning Brief (proposal, not a commitment)

**Session**: `Stage-5-Planning` (2026-12-14) · **Status**: **`PROPOSED` — for the lead's decision** · **Tier**: planning (no
code; no backlog item is created or changed by this document) · **Sources**: `docs/handoff/Programme-Close.md` §3 and §5,
`docs/backlog/backlog-index.md`, `docs/handoff/current-handoff.md`, `docs/project-specifications.md`

## 1. Where the programme stands

Stage 4 (`Valuation Discipline`, PIQ 09) is **complete**: all `WAVE-4.1` … `WAVE-4.19` are `DONE`, the last four closed on
2026-12-14 with **103 of 103 waves `DONE`**. The final gates were Release **0/0**, unit **1090**, integration **248**, render
**admin 24/179** and **analyst 22/128**, smoke **14**, seam **7**, image **`piq/webapi:3.4.3`**, schema **16 migrations / 55
tables**. The backlog's wave table ends at Stage 4, so **Stage 5 does not exist yet** and there is no next Wave to open.

The programme close (`Programme-Close.md`) is the authority for what remains: §3 lists **40 deferred items in six themes**, each
with the trigger that would make it worth opening a session, and §5 names **three tracks in the order this programme would take
them**:

1. **Deployability and browser identity** — nothing else makes the platform usable by anyone but its author.
2. **Real data** — until then the flagship analytics answer *named absence*.
3. **The agent runtime** — the largest gap between the design and the behaviour.

## 2. What the pool holds — measured on 2026-12-14

The six themes, with the trigger that matters for sequencing:

| Theme | Count | What it unblocks |
| :--- | :--- | :--- |
| **A. Deployment & identity** | 6 | The first real user: hosting, TLS, Key Vault, tenant, production database, and how a browser obtains a credential |
| **B. Market data & completeness** | 8 | Any claim about a model, a multiple or a backtest in production |
| **C. The agent layer** | 5 | Any agent turn at all (`POST /api/agents/execute` is `501`) |
| **D. Client & presentation** | 10 | Mostly delivered since the close; several ids are now `DONE` or superseded |
| **E. Records, decisions & vocabulary** | 8 | Architecture notes, notifications scope, stable paging, package decisions |
| **F. Scale & operations** | 3 | Replicas, a portfolio model, a risk surface |

**Two integrity findings**, both of which change how Stage 5 must start:

* **The ids in the programme close were reused.** The close's `WI-0136` is *bulk historical EOD ingestion*; the backlog's
  `WI-0136` is *a tracked ticker's history backfilled*, and it is `DONE`. The same is true of `WI-0160` (*one scheduler* in the
  close; *one scheduler in a multi-replica deployment*, `DONE`, in the backlog) and `WI-0072`. A plan that keys on ids from the
  close would plan work that already exists.
* **Most deferred items are prose bullets, not tracked items.** They appear as `* \`WI-xxxx\` | …` bullets inside old wave
  sections, with no block and no status line. Only a few carry a real status, and several wave-level `*Status*:` lines still
  read `PROPOSED` on waves whose items are `DONE`. The seam check does not read item statuses, so nothing has caught it.

Neither finding is a reason to distrust the delivered work — the waves are closed with evidence — but both must be repaired
**before** a stage is planned on top of them.

## 3. Proposed shape — three waves, in the programme's order

| Wave | Name | Why first | Items |
| :--- | :--- | :--- | :--- |
| **W5.0** | **The pool tells the truth** | A plan must key on titles and real statuses, not on reused ids and stale lines | re-identify the deferred items; give each a block, an id and a status; reconcile the wave-level status lines with their item tables; close `WI-0068` as **declined** (the charter forbids a prediction recommendation, `AGENTS.md` §1) or record the Level-1 conflict it represents |
| **W5.1** | **The first real user** | Track 1: nothing else makes the platform usable by anyone but its author | cloud arm (`WI-0158`), browser credential (`WI-0097`), managed identities (`WI-0042`), resource-scope ACLs (`WI-0043`), the license/audit provider (`WI-0041`) |
| **W5.2** | **Real data** | Track 2: until then the flagship analytics answer *named absence* | bulk historical EOD and its source decision (the close's `WI-0136`), current price/quote instant (`WI-0071`), cross-store consistency (`WI-0072`), option chains and dividends (`WI-0082`), the contract ingestion path (`WI-0138`), the correlation record (`WI-0103`) |

The **agent runtime** (§5's track 3) is deliberately **not** in the first Stage 5 wave set. It is the largest gap, but it needs
`W5.1`'s hosting answer for a pump to run on and `W5.2`'s data for anything to reason about; it is proposed as **Stage 6**, or as
a Stage 5 wave the moment a hosted pump is wanted (the turn loop, the drawer's recorded explanation, the per-role budget and the
capability reconciliation).

## 4. What binds each wave

* **W5.0 has no product change.** It edits the backlog and the programme close's cross-references; the seam must still pass and
  no source file changes.
* **W5.1 is `Significant`** and needs the one thing the platform has never had: an Azure subscription, a tenant and a target
  (AKS or Container Apps). `DEC-110`/`DEC-117` deferred it for a stated reason, so opening it is a **Level-1 decision** and a
  new `DEC-` before any code — the programme close says exactly that.
* **W5.2 is `Standard`** per item but blocked on **provider keys and quotas**, which is a secret/configuration decision
  (`AGENTS.md` §4): the free-tier strategy is recorded, the keys are not in the repository, and a bulk backfill is billable in
  time if not in money.
* **The charter holds throughout**: no prediction, no recommendation, no order — `WI-0068` is the item that tests it, which is
  why the plan asks for it to be closed with a decision rather than opened.

## 5. Gates a Stage 5 wave inherits

The baseline every wave must return to: Release **0/0**, unit **1090**, integration **248**, render **admin 24/179** and
**analyst 22/128**, smoke **14**, seam **7**, image tag bumped, and both stores at **16 migrations / 55 tables** (a schema change
would be migration **17**). The render gate and the smoke test are the deployment evidence; a wave that adds no page runs the
gate and records the unchanged numbers.

## 6. Decisions this plan asks of the lead

1. **Approve the shape** — W5.0 reconciliation, then W5.1 deployability, then W5.2 real data, with the agent runtime deferred to
   a named Stage 6 (or pulled forward as a Stage 5 wave).
2. **Authorize W5.1 as `Significant`** with the Azure/tenant/target choice, or record the decision to keep deferring it and run
   W5.2 first (the data work needs no cloud).
3. **Close `WI-0068`** (*the stock-price prediction recommendation*) as **declined**, with a `DEC-` naming the source conflict
   between `AGENTS.md` §1 and PIQ 07 §6, or say which way the conflict resolves.
4. **Say whether `W5.0` may renumber.** Reused ids mean a clean pool may need new `WI-` numbers; the alternative is keeping the
   old ids and adding titles, which leaves two meanings per id in the record.

## 7. First three moves, once approved

1. **W5.0**: re-identify every deferred item against the code (`WI-0158`'s cloud arm is `PROPOSED`; `WI-0096` and
   `WI-0114` are `DONE`; the close's `WI-0136`/`WI-0072`/`WI-0160` are not the backlog's) and give each a block with a title, a
   status and the trigger. Reconcile the stale wave-level `*Status*:` lines.
2. **W5.1** (if authorized): write the hosting decision (`DEC-`), then the cloud arm's first wave — registry, ingress/TLS, Key
   Vault, the production database, and the browser's credential path — in that order, each closed with numbers.
3. **W5.2**: decide the EOD source (Yahoo bulk vs a paid free-tier alternative), then the bulk ingestion wave, with the
   completeness items (`WI-0071`, `WI-0072`, `WI-0082`, `WI-0138`) beside it.
