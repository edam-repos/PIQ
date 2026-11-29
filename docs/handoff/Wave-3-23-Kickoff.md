# WAVE-3.23 Kickoff · Purge a Tracked Ticker (deferred, unauthorized)

*Seed document for a possible next session: `Session: Stage-3-Wave-3.23` (proposed name — the session chooses its own with
its own decision)*
*Prepared 2026-11-29, after the `WAVE-3.22` refinement closed · entry work item `WI-0196` (last allocated: `WI-0197`) · **not an
authorization***

```
Session: Stage-3-Wave-3.23        single wave (the first of two for this work item)
wave range   WAVE-3.23
item range   WI-0196 … WI-0196
seed         docs/handoff/Wave-3-23-Kickoff.md
state        DEFERRED — needs a Level-1 decision (proposed `DEC-149`) before it opens
next item    DEC-149 (not yet drafted), then WI-0196 — purge a tracked ticker and its dependent rows
```

This is a seed, not a permission. `WI-0196` is `PROPOSED`, destructive and irreversible, and `AGENTS.md` §4 requires
explicit human sign-off for data deletion. Archive (`WI-0195`) is delivered; this wave is the other half of the lead's
"I need to be able to remove or archive a ticker" and it destroys the record the platform exists to keep.

## 1. Open the session like this

Load, in this order: `AGENTS.md`, `docs/project-specifications.md`, the backlog's `WI-0196` section and this brief, then
`DEC-146` and `docs/handoff/Wave-3-21.md`. Draft `DEC-149` (purge: capability, confirmation, cross-store order, what the
audit trail loses) and have the human lead accept it **before** the first delete. Do not start with the route.

## 2. Scope

One work item, destructive: an administrator can **purge** a ticker — the row, its dependent rows, its search documents,
its memory records and its catalog artifacts — where archive kept them. The word in the UI is **Purge**, never Archive;
the confirmation is the ticker typed by hand plus a sentence naming what is destroyed.

| WI | Status | Intent |
| :--- | :--- | :--- |
| `WI-0196` | `PROPOSED` | Purge: administrator-only, irreversible, cross-store; its own authorization and waves |
| `WI-0072` | `PROPOSED` | Cross-store consistency — a dependency of the verification, not of the route |

**No new table, no new package, no security-configuration change.** One route (`DELETE /api/opportunities/{id}`) under
`Administration.Manage`, one client action behind the same capability, one audit statement.

## 3. What already exists — do not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| The archive state | `OpportunityItem.ArchivedAt`/`ArchivedBy` (two nullable columns, the 9th migration) | `DEC-146`, `WAVE-3.21` |
| The lifecycle write contract | `IOpportunityLifecycleRepository` (`ArchiveAsync`/`RestoreAsync`), `OpportunityLifecycleService` | `OpportunityArchiveTests` |
| The routes and their capability | `POST /api/opportunities/{id}/archive` and `…/restore` under `Opportunity.Update`; 401/403/404 | `OpportunityArchiveRouteTests` |
| The filtered list | `OpportunityQueryFilter.IncludeArchived` → `OpportunityRepository.Apply` | `WI-0195` |
| The readers that skip archived rows | `TrackedOpportunities.Tracked()`, used by `TrackedOpportunityReader` and `MemoryMaintenanceJob` | `TrackedOpportunitiesTests` |
| The client's two writes | `PiqApiClient.AddOpportunityAsync`, `ArchiveOpportunityAsync`/`RestoreOpportunityAsync` | `DEC-090`'s amendment paragraph |
| The SQL cascade | **20** configurations `OnDelete(Cascade)` on the opportunity; `ConnectorIngestionRun` is deliberately `SetNull` | the model, `SqlServerModelTests` |
| The search projection | `IKnowledgeSearchRepository.DeleteByOpportunityAsync` deletes PostgreSQL **documents**; there is **no** delete-by-opportunity for **memory records** | `DEC-094`, `PIQ-02-Search-Metadata-Engine.md` |
| The catalog | `IContentCatalog.PurgeAsync` exists; the raw payloads are preserved there | `PIQ-02-Content-Catalog.md` |
| The capability | `Administration.Manage` — `admin` holds it, `pm` and `analyst` do not | `PiqCapabilitiesTests` |
| The gates | `tools/Run-PiqTests.ps1`, `tools/Invoke-ClientRenderCheck.ps1`, `tools/Invoke-HostedSmokeTest.ps1`, `tools/Verify-SessionSeam.ps1` | `DEC-050`, `DEC-131` |

## 4. Design constraints that would bind this wave

1. **Purge is its own act, and it is not archive.** The route exists beside archive and is reachable only with
   `Administration.Manage`; it is never offered to an analyst, and the client hides it behind the capability.
2. **Confirmation is typed.** The client asks for the symbol, compares it to the row's symbol, and says what will be
   destroyed (thesis history, expectation records, notifications, ingestion provenance, bars, news, documents, memories,
   catalog artifacts) before the request is sent. No single click, no undo.
3. **Order across stores is part of the contract.** SQL row last (the cascade is the database's own guarantee), the
   PostgreSQL projection and the catalog before it — or the reverse, decided explicitly in `DEC-149` — and the outcome
   reports what was removed from each store, because a half-purge is the failure mode that must be visible.
4. **The audit trail is destroyed, and the wave says so.** Purging deletes the provenance that explains how the row
   arrived. `DEC-149` must state it, and the client must say it before the request.
5. **A missing memory delete is a gap, not a workaround.** `IKnowledgeSearchRepository` has no delete-by-opportunity for
   memory records; adding one is part of this wave (a contract change in `PIQ.Domain`, implemented in
   `PIQ.Infrastructure`), and `WI-0072` is the consistency check that proves the three stores agree afterwards.
6. **The fixture and the disposable store remain the test surface.** Integration facts seed their own symbols and purge
   them; nothing purges `SMOKE-ZZ`.
7. **The client's third write** would be a third amendment of `DEC-090` — narrowly, for purge only, in the same
   paragraph pattern the first two used.

## 5. Configuration and secrets

Nothing new. `.env` is unchanged; the migration pattern is unused (no schema change is expected). No package reference
changes. The catalog and PostgreSQL connections already exist on the host.

## 6. The decision to take before the first edit (`DEC-149`)

Draft and have accepted, naming: the capability (`Administration.Manage`); the typed-symbol confirmation; the cross-store
order and what each store's partial failure reports; whether purge is refused for a tracked (non-archived) ticker (the
recommended answer: **only an archived ticker can be purged**, so the destructive act always follows a reversible one and
a mis-click on a live row is impossible); whether the memory-record deletion contract is added in this wave (recommended:
yes); and the audit-loss statement.

## 7. Environment and verified commands (2026-11-29)

```powershell
docker compose up -d                                   # postgres, catalog-mssql, rabbitmq (integration suite needs it)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings / 0 errors

dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug -t:Rebuild
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug -t:Rebuild
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 748 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 165 passed / 0 failed

# The hosted group serves the client and the API on one origin; the archive/restore evidence needs `pm`.
pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.23
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Seed-RenderFixture.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm            # 13 routes / 89 assertions (light)
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark
pwsh -File tools/Invoke-HostedSmokeTest.ps1            # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                # 7 checks
```

The app is <http://localhost:5100>. The hosted store's migration is applied by an operator (`dotnet ef database update`
with `PIQ_SQLSERVER_CONNECTION`), never at startup; the local store already holds 9 migrations.

## 8. Traps that have already bitten

1. **`SMOKE-ZZ` is the render fixture** — never archive it and never purge it; the chart routes need its bars and the
   dashboard needs its attribution.
2. **The cascade is the database's, not the code's.** 20 configurations cascade on the opportunity; verify the child
   tables' counts before and after rather than trusting the delete.
3. **`ConnectorIngestionRun` is `SetNull`, not cascade** — a purged opportunity leaves runs whose provenance no longer
   names an opportunity. Decide and record what that means before deleting.
4. **PostgreSQL and the catalog are separate failure domains.** A SQL delete that succeeds while the catalog purge fails
   leaves orphaned artifacts; the route must report per-store outcomes.
5. **There is no memory-record delete-by-opportunity today.** Adding one touches a Domain contract; do it deliberately.
6. **The unique symbol index is not an argument for purge.** Restore already covers a mistaken archive; purge is for a
   symbol that must not remain at all.
7. **`dotnet test` cannot start the VSTest host here**; use `tools/Run-PiqTests.ps1` after a Debug build and read the
   printed build timestamp (`DEC-050`).
8. **Fingerprinted assets** — every client build renames `_framework/*`; hard-refresh before believing a 404 is a defect.
9. **The Event Log provider aborts a local host**; filter it for `dotnet run` (`current-handoff.md` §2).

## 9. Definition of Done

`AGENTS.md` §9 and §7's seam list, plus:

* `DEC-149` recorded as accepted **before** the first delete; `WI-0196` `DONE` with evidence in the backlog.
* `DELETE /api/opportunities/{id}` under `Administration.Manage`: `admin` 200, `pm`/`analyst` 403, anonymous 401,
  unknown id 404, a tracked (non-archived) ticker refused by the decided rule.
* The row and every dependent table are gone (counts before/after), its documents are gone from PostgreSQL, its memory
  records are gone (the new contract), and its catalog artifacts are purged; the outcome names each store.
* The audit trail's destruction is stated in `DEC-149`, in the route's problem/summary and in the client's confirmation.
* The client offers Purge only to a principal holding the capability, requires the typed symbol, and says what is lost.
* Unit and integration facts recorded as numbers; both themes; smoke; seam 0; image `piq/webapi:3.3.23`.
* No new table, no package, no security-configuration change; `DEC-090` amended for the third write.

## 10. First three moves

1. **Draft `DEC-149` and stop there until it is accepted.** No route, no delete, no client action before it.
2. **Prove the stores first** — a throwaway symbol seeded through ingestion and purged in a test, with per-store counts
   before and after, including the new memory-record delete.
3. **Then the route, the client and the numbers** — 401/403/404/200 facts, the typed confirmation in the render check,
   and a fixture left untouched.
