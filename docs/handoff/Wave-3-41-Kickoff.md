# WAVE-3.41 Kickoff · The Admin-Wide Catalog, With Delete

*Seed for a later session: `Session: Stage-3-Wave-3.41` (proposed name — the session chooses its own with its own decision)*
*Prepared 2026-12-06, after `WAVE-3.39` closed · entry work item `WI-0221` · **destructive**, needs `DEC-165` and explicit sign-off*

```
Session: Stage-3-Wave-3.41        single wave
wave range   WAVE-3.41
item range   WI-0221 … WI-0221
seed         docs/handoff/Wave-3-41-Kickoff.md
state        PROPOSED — needs `DEC-165` and the lead's sign-off for a deletion capability
next item    DEC-165, then WI-0221 — an administrator's catalog view across opportunities, with single-artifact delete
```

## Scope

- A catalogue page for `Administration.Manage`: every recorded artifact, filterable by opportunity, provider, category and date, with the
  same list fields as `WAVE-3.40` and a size total per opportunity.
- **Delete one artifact** (`IContentCatalog.DeleteAsync` exists) behind the typed confirmation pattern of `DEC-153`: the act is audited,
  irreversible, and never offered to a reader.
- Tests: 401/403/404 and a delete that removes one artifact and leaves the rest; render for the page's capability gate.

## Binding constraints

- **Deletion is destructive**: `AGENTS.md` §4 requires explicit sign-off, and the route must be `Administration.Manage` with a typed
  confirmation — the same doctrine as `DEC-153`.
- **The purge remains the whole-record act**; this is a single artifact, and the two must not be confused in the UI.
- **No new table or capability**; one page and one route pair.

## First three moves

1. Draft `DEC-165` and get sign-off for the deletion capability.
2. Build the list (reusing the `WAVE-3.40` projection) and the page; prove the refusals.
3. Add single-artifact delete with its audit statement, probe it on a throwaway artifact, then close.
