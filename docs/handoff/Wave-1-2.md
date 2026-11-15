# Wave Handoff Record · `WAVE-1.2` — Data Ingestion Gateway & Free-Tier Connectors

**Session**: `Stage-1-Wave-1.2` · **Date**: 2026-11-15 · **Status**: `DONE`

## Scope

`WAVE-1.2` existed to make data arrive. `WAVE-1.1` built the canonical contracts, the three storage sinks and the
security pipeline, but nothing wrote to any of them: `GET /api/opportunities` answered `200` with an empty
collection because no repository and no collector existed. The wave therefore had to deliver a provider-neutral
way *in* — connector contracts, free-tier connectors, one normalisation path, and a scheduler that runs it — while
keeping the vendor names confined to one infrastructure folder, per `AGENTS.md` §8 and the PIQ 07 design.

The binding constraint was financial, not technical: every connector had to sit inside a free tier (Yahoo public
feeds, Finnhub 60 req/min, SEC EDGAR 10 req/s with a contact `User-Agent`, FRED keyed, public RSS), so a
rate limiter, a capability profile and an explicit "unconfigured" state were acceptance requirements rather than
polish.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0010` | Provider-agnostic connector contracts | `DONE` |
| `WI-0011` | Canonical normalisation pipeline | `DONE` |
| `WI-0012` | Yahoo Finance connector | `DONE` |
| `WI-0013` | Finnhub connector | `DONE` |
| `WI-0014` | SEC EDGAR connector | `DONE` |
| `WI-0015` | FRED macro connector | `DONE` |
| `WI-0016` | News RSS connector | `DONE` |
| `WI-0017` | Hangfire job server & secured dashboard | `DONE` |
| `WI-0018` | Recurring ingestion & indexing jobs | `DONE` |

## What changed

- **Contracts (`PIQ.Domain`).** `ProviderVocabulary` carries the words the architecture needs and code would
  otherwise invent: six data categories, four delivery modes, six freshness grades, an eight-member
  `[Flags]` capability set, entitlement and quota (with `Unlimited`, `IsRateLimited`, `AllowsRows`).
  `ProviderCapabilityProfile` answers `Supports`/`Serves`/`ProvidesDataset` and produces `ProviderProvenance`;
  `ProviderExchange` fixes the four request shapes and the response envelope. Connectors are contracted as
  `IMarketDataProvider`, `IFinancialDataProvider`, `INewsProvider`, `IMacroDataProvider`, and reachable only
  through `IConnectorProviderRegistry`, which resolves by *category + capability* and reports unconfigured
  connectors instead of failing silently.
- **One write path (`PIQ.Infrastructure.Connectors`).** `CanonicalDataNormalizer` dispatches to five
  vendor readers (`YahooPayloadReader`, `FinnhubPayloadReader`, `FredPayloadReader`, `RssPayloadReader`,
  `SecEdgarPayloadReader`); nothing outside `Normalization` knows a vendor key name. `CanonicalIngestionService`
  is the only writer: it resolves or creates the `OpportunityItem`, computes a deterministic
  `CanonicalFingerprint` per fact (provider, entity, natural key, effective date, content hash), skips what is
  already recorded, writes canonical rows, archives the raw payload in the content catalog and indexes the
  searchable text — then records a heartbeat row (`ConnectorIngestionRuns`) and one row per fact
  (`ConnectorIngestionRecords`).
- **Five connectors.** Yahoo (EOD bars, quote, ticker profile), Finnhub (quote, profile, company news), SEC EDGAR
  (companyfacts, companyconcept segments, submissions), FRED (macro series) and RSS/Atom news. Each declares its
  profile — categories, mode, freshness, capabilities, quota, terms version — and each is inert but visible when
  its key is absent.
- **Rate limiting and transport.** `ProviderRequestGate` is a sliding-window limiter sized from the profile
  quota (no Polly dependency); `ProviderHttpClient` owns timeouts, the user agent, per-provider headers and the
  mapping of transport failures to `ProviderTransportException`.
- **Scheduler (`PIQ.WebAPI` + `PIQ.Application`).** `AddPiqScheduling` puts Hangfire 1.8.25 on the SQL Server
  system of record; `MapPiqSchedulerDashboard` mounts `/hangfire` behind
  `.RequireAuthorization(PiqCapabilities.AdministrationManage)`. Five recurring jobs run in UTC:
  `piq-market-data-hourly`, `piq-news-hourly`, `piq-eod-indexing-daily`, `piq-connector-audit-weekly`,
  `piq-memory-maintenance-monthly`. Jobs take interfaces, never Hangfire types, and the ingestion service is
  scoped, so a job writes through exactly the same unit of work as a request.
- **Two new tables** (`ConnectorIngestionRuns`, `ConnectorIngestionRecords`) with a unique fingerprint index,
  an `OpportunityId` foreign key (`ON DELETE SET NULL`, so history survives a purge) and a cascade from run to
  records; migration `20261115161751_Wave12ConnectorIngestion` applied to `PIQ_SystemOfRecord`.
- **Configuration.** `PIQ:Connectors` (base URLs, timeouts, macro series, news feeds), `PIQ:Scheduling`
  (`Enabled` false in `appsettings.json`, true only in `appsettings.Development.json`), and three optional
  secrets declared in `.env.example`: `FINNHUB_API_KEY`, `FRED_API_KEY`, `SEC_USER_AGENT`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | **0 warnings, 0 errors** (all 8 projects, WASM included) |
| Unit suite (`PIQ.UnitTests`) | **137 passed**, 0 failed, 0 skipped |
| Integration suite (`PIQ.IntegrationTests`, compose group up) | **38 passed**, 0 failed, 0 skipped |
| `dotnet ef database update --context SqlServerDbContext` | `20261115161751_Wave12ConnectorIngestion` applied; both foreign keys verified in `sys.foreign_keys` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 — after one correction to check 3 (below) |

Suites were executed by an in-process reflection runner because `dotnet test` cannot start the VSTest host in
this session (`Win32Exception (5)` at `DefaultEngineInvoker.SetParentProcessExitCallback`); the trap, its
evidence and the follow-up item (`WI-0073`) are recorded in `docs/validation/validation-index.md` and
`current-handoff.md` §6. The test code and the assertions are the ordinary xunit ones — only the host differs.

Acceptance evidence per work item is in `docs/backlog/backlog-index.md` (`WAVE-1.2`, one `*Evidence*` line each).

**The seam check was corrected here, not bypassed.** Its check 3 compared session rows as `[version]` triples and
so reported "out of order: `Stage-1-Wave-1.2` follows `Stage-1-Wave-1.16`" against a history that is truthful:
backlog revision 2.1 inserted `WAVE-1.7` … `WAVE-1.16` ahead of `WAVE-1.2`, so delivery order is `1.1`, `1.7` … `1.16`,
`1.2`. The check now enforces what the seam requires — append-only rows, non-decreasing dates, one row per session,
and the handoff matching the newest row — and the script passes 7/7. `docs/validation/validation-index.md` records
the correction additively.

## Residual (reported, not changed)

- **No current/last price reaches SQL Server.** Yahoo and Finnhub both deliver a last price and a quote instant;
  `MarketStatistics` (PIQ 05) has no field for either, so both are normalised and then dropped. A canonical-model
  change is a Level-1 decision, so it is logged as `WI-0071` rather than absorbed.
- **Cross-store consistency is one-directional.** Canonical rows commit first; the PostgreSQL projection is
  indexed afterwards. A projection failure marks the run `Failed` and leaves the rows in place, so search can lag
  until the monthly rebuild. Logged as `WI-0072`.
- **Provider payloads are archived as `Other`.** `ContentArtifactCategory` has no provider-payload member, so
  market-data and news payloads cannot be listed or purged apart from research material. Logged as `WI-0074`.
- **`dotnet test` remains unusable in restricted sessions.** The runner that produced the numbers above lives
  outside the repository; making it a first-class tool is `WI-0073`.
- **The recurring job bodies are proven at orchestration level** (`RecurringJobTests`, capability resolution,
  fan-out, failure isolation) **and their registration in storage** (`SchedulingDashboardTests`), but no test
  advances a clock to observe Hangfire actually fire one. That is a scheduler-integration test, not a connector
  test, and was deliberately not invented here.
- **`WAVE-1.2` still owes nothing to `WAVE-1.3`**: `GET /api/opportunities` remains the placeholder that returns an
  empty collection, and `POST /api/thesis` / `POST /api/agents/execute` still answer `501` after authorization.

## Next

`WAVE-1.3` — Canonical Opportunity Repository & Thesis Management Engine (`WI-0019` … `WI-0023`), in a new session
seeded with `docs/handoff/Wave-1-3-Kickoff.md`. Do not extend this session: per `AGENTS.md` §7 a closed wave is
never re-opened; refinements start `Session: Stage-1-Wave-1.2-Refinement`.
