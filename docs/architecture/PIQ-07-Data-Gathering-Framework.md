# PIQ-07 · Data Gathering Framework

*Architecture Markdown derived from `docs/overview/PIQ 07 Data Gathering Framework.docx`*  
*Written by `WAVE-1.14` · Work Item `WI-0066` · implementation arrives in `WAVE-1.2` (`WI-0010` onward)*

---

## 1. Purpose & Scope

PIQ 07 defines the **information acquisition layer**: everything that enters PIQ — market data, financial
statements, news, filings, options activity, insider transactions, industry publications, economic indicators —
passes through this framework and is transformed into the Canonical Opportunity Model. The source document is
explicit that the layer is not a data pump (§1–§4):

> Investment understanding is created through the convergence of multiple sources of evidence rather than
> reliance on any single indicator or provider.

Three consequences shape every design decision below.

1. **Provider-agnostic.** A new provider, a new data category, or a new form of intelligence is added through a
   standard integration pattern — never by changing downstream analytics, knowledge services or agent workflows.
2. **Source-independent.** The framework records *what* the evidence is and *where it came from*, not which vendor
   supplied it. A consumer must not be able to tell Yahoo from Finnhub by looking at canonical data.
3. **Separation of concerns.** Acquisition, knowledge creation and investment intelligence are three layers. The
   framework owns only the first; it does not compute MOIF scores, thesis confidence or narrative interpretation.

```
Connector (provider SDK / HTTP / file)          ← provider-specific, replaceable, sandboxed
   ↓ IMarketDataProvider · IFinancialDataProvider · INewsProvider · IFilingProvider · IMacroProvider
Normalizer (per category)                       ← the only place that knows provider payload shapes
   ↓ Canonical Opportunity Model (PIQ 05)
Sinks: SQL Server canonical rows · PostgreSQL tsvector/JSONB · Edam content catalog (+ provenance, + audit)
```

---

## 2. Collection Modes

PIQ 07 §5 and the source table distinguish three collection modes. They differ in scheduling, entitlement cost and
failure semantics, so the framework models them explicitly rather than treating "fetch" as one operation.

| Mode | Trigger | Typical categories | Failure semantics |
| :--- | :--- | :--- | :--- |
| **Active / scheduled** | Periodic job (Hangfire), per provider quota | Quotes, fundamentals, options chains, macro series | Retry with backoff; a missed window is backfilled on the next run; staleness is visible in metrics |
| **Passive / event-driven** | New artifact appears (RSS item, filing index entry, press release) | News, filings, M&A announcements, insider Form 4 | At-least-once delivery; idempotent by source identifier; a failed item is quarantined, not dropped |
| **On-demand** | Human or agent requests enrichment for one opportunity | Deep filing retrieval, transcript pull | Bounded by capability (`Provider.Publish` / read capabilities) and returns a job handle, never a blocking call |

**Rule.** Scheduled collection may be late; it may never be silently absent. Every run writes a heartbeat row with
its window, provider, item count and outcome, so "no data" is distinguishable from "collector never ran".

---

## 3. Category Profiles

Each category declares a **profile**: what it can deliver, what it cannot, and what it costs. The source document
makes this concrete for options (§5, §16): Alpaca's free indicative feed is *not* a real-time consolidated OPRA
feed, and the provider profile must distinguish the two. The same discipline applies everywhere — a free tier that
returns delayed quotes is a different capability from one that returns consolidated real-time trades.

```
ProviderProfile {
  ProviderId, Category, Mode,
  Capabilities     : { Delayed, RealTime, Consolidated, Adjusted, EventDriven, Bulk, Backfill }
  Freshness        : { Realtime, Delayed15m, EndOfDay, Weekly }
  Quota            : { RequestsPerMinute, RequestsPerDay, RowsPerCall }
  Entitlement      : { Free, Licensed, Internal }
  Provenance       : { Vendor, Feed, TermsVersion }
}
```

Consumers ask for a **capability**, never for a provider. "Give me end-of-day adjusted closes" is a request the
router can satisfy from several providers; "use Yahoo" is not a request the domain is allowed to make.

---

## 4. Supplemental Opportunity Intelligence

PIQ 07 §6–§13 names four categories that the baseline connector set does not cover. They are *data categories*, not
new services: the source explicitly recommends folding them into the existing provider framework (§15).

| Category | Collection mode | Indicators named in the source | Notes carried into the design |
| :--- | :--- | :--- | :--- |
| Call and put options | Active | Put/call ratio, volume, open interest, implied volatility, unusual activity | Options are also used for hedging, so the activity is evidence of *positioning*, not of direction (§7) |
| Mergers and acquisitions | Passive, event-driven | Announcement, buyer/target role, premium, transaction value, deal status | Deal status is a state machine with revisions; every transition is an event, not an overwrite (§9) |
| Negative press coverage | Passive, event-driven | Sentiment classification, severity, credibility, frequency | Impact depends on significance and whether the market already reacted — the framework records both the article and the reaction window (§11) |
| Insider trading activity | Passive, event-driven | Transaction size, frequency, ownership change, coordinated buying/selling | Sales may reflect scheduled plans or personal needs; the record keeps the plan reference so the interpretation is not the framework's job (§13) |

Each category lands in the canonical model as **facts with provenance** (a filing, an article, a chain snapshot, a
transaction), plus derived indicators that are recomputable from those facts. Sentiment is a provider-or-model
output, so it is stored as an indicator with its model identifier and version — never as a property of the company.

---

## 5. Normalization & Sinks

The normalizer is the only component that knows a provider's payload shape. Its contract:

1. **Canonicalize.** Map provider fields to `PIQ 05` entities; never leak vendor names, vendor IDs or vendor-specific
   enumerations.
2. **Fingerprint.** Derive a deterministic surrogate key (provider + natural key + effective date) so re-delivery is
   idempotent and a correction is a new version, not a duplicate row.
3. **Preserve the raw.** Unstructured payloads (filings, articles, transcripts, chain snapshots) go to the Edam
   content catalog through `IContentCatalog` with addressing `/{opportunityId:N}/{category}/{fileName}`; the canonical
   row stores the catalog reference. Nothing is fetched and then discarded.
4. **Index the text.** Searchable text is written to PostgreSQL (`tsvector` over the text, `JSONB` metadata) so later
   analysis can retrieve evidence by meaning rather than by table.
5. **Record provenance.** Every write carries provider, feed, retrieval timestamp, terms version and the job that
   performed it. Provenance is not metadata garnish: it is how a reviewer answers "where did this number come from".

The three sinks are already proven (`WAVE-1.1`, `WAVE-1.7`); `WAVE-1.2` adds only the write path
`connector → normalizer → sinks`.

---

## 6. Quality, Timeliness & Failure Isolation

The source document measures the framework by "quality, completeness, timeliness and diversity" (§3). Those become
observable controls, not aspirations:

| Control | Mechanism |
| :--- | :--- |
| Completeness | Per-run item counts against the previous run's window; a drop beyond a threshold raises an alert rather than passing silently |
| Timeliness | Each canonical fact carries `ObservedAt` and `AsOfDate`; freshness is a queryable property, so a stale series cannot be mistaken for a current one |
| Diversity | Provider mix per category is exposed; a category served by one free-tier provider is flagged as a single point of failure |
| Idempotency | Fingerprinted writes; replaying a window produces no duplicates and no lost corrections |
| Isolation | A failing provider cannot block the run: each connector executes under its own timeout, retry budget and quarantine list |
| Entitlement | The license provider (`WI-0041`) gates categories by subscription; a free-tier deployment simply lacks the capability instead of failing mid-run |

**Quota discipline.** Free-tier providers are the design constraint, not an afterthought: the router schedules
category runs against declared quotas and refuses to exceed them, preferring a delayed-but-complete series over a
partial real-time one.

---

## 7. Security & Scheduling

- Every connector is a **security principal** (PIQ 06 §3.5–§3.6) with only the capabilities its category needs;
  connector identities and least-privilege assignment are `WI-0042`, scope ACLs are `WI-0043`.
- Outbound calls carry no PIQ user identity unless the collection was user-initiated (on-demand mode), in which case
  the originating principal is recorded in provenance for audit.
- Scheduling is Hangfire in-process (`AGENTS.md` §8): one recurring job per provider/category pair, with jitter,
  a per-provider concurrency limit of one, and a run-history table that the UI can read.

---

## 8. Conflict Recorded — the Prediction Model Recommendation

PIQ 07 §6 (source paragraphs 17–26) recommends building "a multi-factor prediction model" over six signal categories
that emits a "probability-based outlook for stock price direction, such as bullish, bearish, or neutral" across 1, 5
and 30 day horizons.

That recommendation **conflicts with higher-authority direction** and is therefore recorded, not adopted:

| Source | Statement | Authority |
| :--- | :--- | :--- |
| `AGENTS.md` §1 | PIQ is **NOT** a "prediction engine"; guardrail: *"Analytics determine facts; AI explains meaning."* | Level 3 (governance) |
| `AGENTS.md` §4 | AI agents MUST NOT "fabricate ungrounded price targets" | Level 3 (governance) |
| `project-specifications.md` §1 | Same non-goal and guardrail restated as the phase-1 baseline | Level 2 (delivery workspace) |
| PIQ 07 §6 | Build a bullish/bearish/neutral probability model for 1/5/30-day horizons | Level 3 (source specification) |

Per `AGENTS.md` §3 the conflict is reported to the human lead, not resolved by the implementer. What the framework
*does* support without a ruling: collecting all six signal categories, computing **factual** indicators from them
(put/call ratio, premium, sentiment score with model provenance, insider net activity, valuation multiples, momentum),
and explaining those facts. What it does **not** do until a decision is recorded: emit a directional price forecast.

The recommendation is tracked as `WI-0068` (`PROPOSED`), open for a Level-1 decision.

---

## 9. Traceability

| Layer | Artifact |
| :--- | :--- |
| Requirements | `docs/overview/PIQ 07 Data Gathering Framework.docx`; `docs/project-specifications.md` §connectors |
| Canonical target | `docs/architecture/PIQ-05-Canonical-Data-Model.md` |
| Sinks | `docs/architecture/PIQ-02-Content-Catalog.md`, `docs/architecture/PIQ-02-Search-Metadata-Engine.md` |
| Identity & entitlements | `docs/architecture/PIQ-06-Security-Connector.md` (`WI-0041`–`WI-0043`) |
| Work | `docs/backlog/backlog-index.md` `WAVE-1.2` (`WI-0010`…`WI-0018`), `WI-0068` |
