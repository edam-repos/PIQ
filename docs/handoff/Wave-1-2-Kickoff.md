# WAVE-1.2 Kickoff · Data Ingestion Gateway & Free-Tier Connectors

*Seed document for a **new session**: `Session: Stage-1-Wave-1.2`*  
*Prepared 2026-11-14 · entry work item `WI-0010` · nothing in this document is a new requirement — it is the result of
reading the backlog, the architecture documents and the code so the next session does not have to.*

---

## 1. Open the session like this

Load, in this order:

1. `AGENTS.md` — governance, workflow, Definition of Done.
2. `docs/project-specifications.md` — technology baseline.
3. `docs/backlog/backlog-index.md` → `### Wave 1.2` (`WI-0010`…`WI-0018`). This is the only scope.
4. `docs/architecture/PIQ-07-Data-Gathering-Framework.md` — the design input for this wave.
5. This file.

Do not re-open `WAVE-1.1`, `1.7`…`1.15`: they are closed. If something here conflicts with the backlog, the backlog
wins and the conflict is reported (`AGENTS.md` §3), not resolved quietly.

---

## 2. Scope

| WI | Status | Intent |
| :--- | :--- | :--- |
| `WI-0010` | `READY` | Connector interfaces + `ProviderCapabilityProfile` in `PIQ.Domain.Interfaces` |
| `WI-0011` | `ANALYZED` | `CanonicalDataNormalizer` in `PIQ.Infrastructure.Connectors` → canonical entities |
| `WI-0012` | `ANALYZED` | `YahooConnector` (`IMarketDataProvider`): EOD bars, quotes, ticker profile |
| `WI-0013` | `ANALYZED` | `FinnhubConnector`: quotes, profiles, market news; 60 req/min limiter |
| `WI-0014` | `ANALYZED` | `SecEdgarConnector`: 10-K/10-Q, corporate actions; 10 req/s + User-Agent |
| `WI-0015` | `ANALYZED` | `FredConnector` (`IMacroDataProvider`): rates, CPI, GDP, unemployment |
| `WI-0016` | `ANALYZED` | `NewsRssConnector` (`INewsProvider`): RSS/Atom → `NewsItem` + `tsvector` |
| `WI-0017` | `ANALYZED` | Hangfire on SQL Server + `/hangfire` secured by `Administration.Manage` |
| `WI-0018` | `ANALYZED` | Recurring jobs: hourly market/news, daily EOD indexing, weekly audit, monthly memory |

Out of scope, already logged: `WI-0067` (PIQ 01/03/08 documents, triggered later), `WI-0068` (prediction decision),
`WI-0041`–`WI-0043` (license/audit provider, connector identities, scope ACLs).

---

## 3. What already exists — do not rebuild it

| Capability | Where | State |
| :--- | :--- | :--- |
| Canonical entities | `src/PIQ.Domain/Models` | `OpportunityItem` + `TradeBar`, `MarketStatistics`, `FinancialPeriod`, `SegmentPerformance`, `NewsItem`, `OptionContract`, `IndustryProfile.IndustryEvents`, `CorporateEvent` all exist |
| Security pipeline | `src/PIQ.Infrastructure/Security`, `src/PIQ.WebAPI/Security` | Application token → JWT (`PIQ.EntraId` mocked, `PIQ.LocalDevelopment`) → one policy per capability → audit |
| Relational store | `src/PIQ.Infrastructure/Persistence` | EF Core 10, `SqlServerDbContext`, migrations applied to `PIQ_SystemOfRecord` |
| Search | `src/PIQ.Infrastructure/Search` | PostgreSQL `tsvector` + `JSONB`, `piq_search_documents(...)` |
| Content catalog | `src/PIQ.Infrastructure/Catalog` | `IContentCatalog` over Edam, `/{opportunityId:N}/{category}/{fileName}`, streaming, purge |
| Configuration | `src/PIQ.Infrastructure/Configuration` | `${NAME}` placeholders resolved from `.env`/environment (`DEC-015`, `DEC-016`) |
| Test harness | `tests/` | 90 unit + 29 integration, `Category=Integration` trait, `PiqWebApplicationFactory`, `MockEntraWebApplicationFactory` |

Follow the existing composition style: one `AddPiqXxx(this IServiceCollection, IConfiguration)` extension in
`PIQ.Infrastructure`, registered in `Program.cs` beside `AddPiqSecurity` / `AddPiqSqlServerPersistence` /
`AddPiqPostgreSqlSearch` / `AddPiqContentCatalog`.

---

## 4. Design constraints that bind this wave

From `PIQ-07` (derived from the Word specification) and the guardrails:

1. **Provider-agnostic.** Consumers depend on connector interfaces and ask for a *capability*, never a vendor.
2. **Capability profiles declare limits.** `ProviderCapabilityProfile` must express mode (active/passive/on-demand),
   freshness (real-time / delayed / EOD), dataset, quota and entitlement — mirroring PIQ-07 §3, including the
   indicative-vs-consolidated distinction the source calls out for options feeds.
3. **The normalizer is the only vendor-aware code.** Everything downstream sees canonical entities plus provenance
   (provider, feed, retrieval time, terms version, job id).
4. **Idempotency by fingerprint.** `(provider, natural key, effective date)` so re-delivery is harmless and a
   correction is a new version, not a duplicate.
5. **Three sinks, one write path.** Canonical row in SQL Server, searchable text in PostgreSQL, raw artifact through
   `IContentCatalog`; the canonical row stores the catalog reference.
6. **A failing provider cannot block a run** — per-connector timeout, retry budget, quarantine list.
7. **No directional price forecast.** Facts and recomputable indicators only (`AGENTS.md` §1/§4; prediction
   recommendation is `WI-0068`, awaiting a human decision).

---

## 5. Configuration & secrets this wave will add

Same mechanism as the rest of the platform (`DEC-015`, `DEC-016`, `DEC-011` — options are read at resolution time,
so tests can substitute them):

```
appsettings.Development.json →  "ApiKeys": { "Finnhub": "${FINNHUB_API_KEY}", "Fred": "${FRED_API_KEY}" }
                                "Connectors": { "Sec": { "UserAgent": "${SEC_USER_AGENT}" } }
.env / .env.example          →  the values, with placeholders in the example
Program.cs                   →  add the new keys to EnvironmentPlaceholders.ApplyTo(...)
```

No key gets a compiled default. A missing key must fail at startup for the connectors that require it, or degrade
explicitly (connector disabled + logged), never silently collect nothing.

---

## 6. Decisions to take at the start of the session

| Decision | Why it needs an explicit call |
| :--- | :--- |
| Hangfire packages (`Hangfire.AspNetCore`, `Hangfire.SqlServer`) | Baseline technology (`AGENTS.md` §8) → in scope, but it is a new dependency: record it in the wave section |
| RSS parsing (`System.ServiceModel.Syndication` vs `XDocument`) | Both work; the BCL package avoids hand-rolled XML but is still a package add — pick one and say why |
| Resilience (`Polly` vs a hand-rolled retry/limiter) | Polly is **not** in the baseline. Prefer `HttpClient` + a small typed limiter unless a retry policy is genuinely needed; if Polly is proposed, it needs §4 sign-off |
| Options connector | `OptionContract` exists and PIQ-07 §4 lists options, but no wave item covers it — leave it, and log anything discovered |

---

## 7. Environment & verified commands

```bash
docker compose up -d          # piq-postgres (5432), piq-catalog-mssql (1434), catalog-db-init (exits 0)
dotnet build PIQ.slnx -c Release -warnaserror
dotnet test PIQ.slnx -c Debug                                  # 119 passing today
dotnet test PIQ.slnx -c Debug --filter "Category!=Integration"  # Docker-free inner loop
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj
```

Edam catalog suite (sibling repository):

```bash
cd ../Edam && dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests    # 12/12
```

`dotnet test` works there only where the MTP CLI can open its named pipe; inside this agent sandbox it is refused
(`NamedPipeClientStream.TryConnect` → `UnauthorizedAccessException`), which is why `dotnet run` is the entry point.
`../Edam/global.json` (commit `9dc0193`) carries the runner opt-in.

---

## 8. Traps that have already bitten — expect them again

| Trap | What to do |
| :--- | :--- |
| Options captured at registration time | Read options at *resolution* time (`DEC-011`); the integration factory substitutes config after the host is built |
| `.env` is loaded by the app, not by the shell | `set -a; . ./.env; set +a` before any `curl` |
| Only one PostgreSQL can bind 5432 | The `piq` compose group owns it (`DEC-012`); stop `edam-postgres`/`aletheia-postgres` rather than remapping |
| `Microsoft.Data.SqlClient` resolves to 6.1.7 | `TrustServerCertificate=True` is mandatory for the container |
| Edam is patched in place | Nine edits (`DEC-014` + addendum); a future upstream sync can drop them — the 12-test catalog suite is the canary |
| `TradeBars.[Open]/[High]/[Close]` are T-SQL keywords | Bracket them in hand-written SQL |
| Catalog deletes while a reader is open | `FileShare.ReadWrite | FileShare.Delete` is already in place; do not "simplify" it |
| Tests that need `AppContext.BaseDirectory` vs temp | `TestPaths.NewDir` exists in Edam for this reason |
| `dotnet test` on Edam | See §7; do not chase it again |

---

## 9. Definition of Done for this wave

Per `AGENTS.md` §9, plus the wave-specific additions:

- [ ] `dotnet build PIQ.slnx -c Release -warnaserror` → 0 warnings, 0 errors.
- [ ] Full suite green; new connector tests use a stubbed `HttpMessageHandler`, not the live internet.
- [ ] At least one end-to-end path proven against the real sinks: connector → normalizer → SQL row + PG search entry
      (+ catalog artifact where the source is a document).
- [ ] Every work item carries evidence in `backlog-index.md` and a row in `docs/validation/validation-index.md`.
- [ ] `docs/handoff/current-handoff.md` and a `Wave-1-2.md` closure record updated.
- [ ] Secrets: no key in a tracked file; `.env.example` documents the new names.

---

## 10. First three moves

1. `WI-0010`: write the four interfaces + `ProviderCapabilityProfile` in `PIQ.Domain.Interfaces`, with unit tests that
   assert a consumer can be written against the abstractions alone.
2. `WI-0011`: `CanonicalDataNormalizer` with a fixture payload per provider shape — this is where idempotency and
   provenance get decided, and everything after depends on getting it right.
3. `WI-0012`: one connector end to end (Yahoo), through the normalizer into all three sinks, before writing the other
   four. Five connectors sharing an unproven write path is four too many.
