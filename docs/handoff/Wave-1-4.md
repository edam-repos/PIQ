# Wave Handoff Record · `WAVE-1.4` — Multi-Factor Analytics, Expectation Governance & Event Intelligence

**Session**: `Stage-1-Wave-1.4` · **Date**: 2026-11-16 · **Status**: `DONE`
**Successor**: `docs/handoff/Wave-1-5-Kickoff.md` (`WAVE-1.5`, items `WI-0030` … `WI-0034`)

## Scope

`WAVE-1.4` existed to turn a repository that could *hold* an opinion into one that can *price* it. `WAVE-1.3` ended
with a canonical opportunity, reported financials and a living thesis, but the platform could not answer its own
central questions: how good is this opportunity on seven axes, what does the composite say, what did the analyst
expect and how far off was reality, where did the return actually come from, and what does an event do to all of it.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0024` | MOIF 7-dimension scoring | `DONE` |
| `WI-0025` | Composite intelligence score, persisted | `DONE` |
| `WI-0026` | Expectation governance & scenario analysis | `DONE` |
| `WI-0027` | Total return performance attribution | `DONE` |
| `WI-0028` | Corporate / industry / macro event ingestion with `jsonb` metadata | `DONE` |
| `WI-0029` | Event impact scoring & recalibration | `DONE` |

The binding constraint was that no number may arrive without its evidence, and no score may be edited by anything
that is not a recomputation. That produced the wave's shape: seven pure scorers, one composite that renormalises over
what the evidence could actually score, an assessment row that stores the score *and* the fingerprint of the inputs
that produced it, and an event pipeline that records its deltas **beside** the composite (`RiskAdjustment`,
`ConfidenceAdjustment`, `OpportunityAdjustment`, `TriggerEventId`) instead of writing a new composite as if the
analytics had produced it.

## What changed

- **Seven dimensions (`WI-0024`).** `MoifScoringContracts` (dimension enum, sub-score with `Available`/`Unavailable`,
  scorecard, context), `MoifScoring` (the shared arithmetic: clamp, round, scale, weighted mean that renormalises over
  available inputs, standard deviation, annualised volatility, maximum drawdown) and seven scorers — market
  structure, security strength, technical confirmation, contract quality, risk/reward, historical analogue and thesis
  integrity. Every scorer is a pure `static` function of the context and returns either a score with its rationale and
  evidence lines or an unavailability reason; thesis integrity delegates to `ThesisHealthCalculator` so the platform
  keeps one health number (`DEC-035`, `DEC-037`).
- **The composite (`WI-0025`).** `MoifCompositeCalculator` aggregates by weighted mean over available dimensions and
  computes the four companions — opportunity, risk (`RiskProfileScorer`, higher = riskier), confidence
  (`EvidenceDepthCalculator`, evidence depth) and predictability (`PredictabilityCalculator`, environmental
  stability), plus event sensitivity (`EventSensitivityCalculator`) and the thesis health it read. `OpportunityMetricAssessment`
  (new table) records the seven composite numbers, the available-dimension count, the rationale, the fingerprint, the
  per-dimension detail as JSON, the three event deltas and the triggering event. The fingerprint hashes the evidence —
  bars, financials, contracts, events, thesis, counts — and never `AsOf` (`DEC-039`).
- **Expectations (`WI-0026`).** `ExpectationGovernanceCalculator` reads the latest recorded measure, derives the anchor
  (mean), the dispersion (population σ floored at 5 % of the anchor) and the Bull/Base/Bear scenarios at ±2σ with
  half-σ bands, then reports the realised variance and the resolved share of the expectations. Confidence and
  predictability are passed through from the stored metrics — the governance engine never recomputes a number the
  analytics owns (`DEC-042`). `ExpectationScenarioAssessments` (new table) stores the assessment with its evidence
  fingerprint.
- **Attribution (`WI-0027`).** `PerformanceAttributionCalculator` resolves the position strategy from the recorded
  contracts (covered call, cash-secured put, equity), measures capital gain between the first and last recorded
  `Close`, prices premium from the recorded mids, sums dividends recorded inside the window, and returns parts that
  add to the total because each is rounded once (`DEC-044`). `SharpeRatio` became nullable — a window that never
  dispersed has no ratio, and `0` would be a measurement, not an absence. `PerformanceRecords` gained a bounded
  `Strategy` column; one row per measurement date, so re-attribution replaces the session's row.
- **Events in (`WI-0028`).** Ingestion now writes a PostgreSQL `jsonb` `EventMetadataEntry` per corporate and industry
  event, after the canonical rows and search documents, in the same run. Identity is
  `DeterministicGuid("event-metadata|" + ingestion fingerprint)`, so a replay updates rather than duplicates
  (`DEC-043`); an event that measured no impact records JSON `null` rather than an invented zero.
- **Events out (`WI-0029`).** `EventImpactCalculator` classifies (recorded classification wins over a derived one),
  measures magnitude against the 25-point material band, decides notification at 40 points and implicates assumptions
  by shared significant tokens. `EventScoreAdjustmentCalculator` derives the deltas (negative: opportunity
  −magnitude/4, risk +magnitude/4, confidence −magnitude/4; positive mirrored at /8). `EventImpactService` runs the
  four steps — resolve, assess assumptions, classify, recompute — through the same `IOpportunityMetricsService` an
  analyst uses, writes `EventRecalibrations`, and raises a `UserNotifications` row for a material negative event.
  Four routes: `POST /api/events/{id}/recalibrate`, `GET /api/opportunities/{id}/recalibrations`,
  `GET /api/notifications`, `POST /api/notifications/{id}/read`.
- **Platform.** Two composition-root registrations per new concern (`TryAddScoped`), four endpoint mappings
  (`MapPiqAttributionEndpoints`, `MapPiqExpectationEndpoints`, `MapPiqEventIntelligenceEndpoints` and the extended
  `AnalyticsEndpoints`), three migrations (`WAVE14_CompositeIntelligence`,
  `WAVE14_ExpectationAndEventIntelligence`, `WAVE14_PerformanceAttribution`) taking the schema to 47 tables, and four
  new tables. Capabilities reused as they are: `Opportunity.Read`, `Opportunity.Update`, `Analytics.Execute`.

## Decisions recorded

`DEC-035` dimensions are pure per-dimension functions · `DEC-036` sub-scores are derived evidence, JSON detail only ·
`DEC-037` thesis integrity *is* thesis health · `DEC-038` current price is the latest recorded close ·
`DEC-039` the fingerprint excludes the clock · `DEC-040` confidence ≠ predictability · `DEC-041` risk points upward
and event deltas are recorded beside the composite · `DEC-042` scenarios are bands the records support ·
`DEC-043` one metadata row per ingested event, keyed by the ingestion fingerprint · `DEC-044` an attribution records
its strategy and a Sharpe it cannot measure is `null` · `DEC-045` digital memory indexes facts, it does not copy
them · `DEC-046` the agent runtime is a package and procurement decision.

## Validation

- `dotnet build PIQ.slnx -c Release` → **0 warnings, 0 errors**.
- Unit suite → **255 passed / 0 failed / 0 skipped**.
- Integration suite (system of record `PIQ_SystemOfRecord`, PostgreSQL and catalog containers up) →
  **82 passed / 0 failed / 0 skipped**.
- `pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.
- Schema → **47 tables, 7 migrations applied**; `SqlServerModelTests` confirms the four new tables and the bounded
  `Strategy` column.

Claim-by-claim evidence, including the hand-computed arithmetic each test pins, is in
`docs/validation/validation-index.md` § `WAVE-1.4`.

## Discoveries logged, not absorbed

Ten `PROPOSED` items carry what this wave found and deliberately did not build: `WI-0079` (macro fingerprints are
not opportunity-scoped, so a second opportunity ingesting the same observation writes nothing — observed live),
`WI-0080` (no HTTP reader for the `jsonb` event metadata), `WI-0081` (no write path for `ExpectationRecord`, so
governance reads a record only a fixture can create), `WI-0082` (no option-chain or dividend ingestion, so premium and
dividend attribution is fixture-only today), `WI-0083` (a stored scenario assessment cannot name the measure it
analysed), `WI-0084` (a zero anchor collapses the dispersion floor), `WI-0085` (no connector records a measured event
impact, so the notification threshold is unreachable from live ingestion), `WI-0086` (`IndustryEvent` is keyed by
`int`, so the `Guid`-shaped recalibration route cannot address one) and `WI-0087` (a notification has no recipient) and `WI-0088` (one identity for an industry event across both stores).

## Refinement (`Session: Stage-1-Wave-1.4-Refinement`, 2026-11-21)

The wave closed with eight of its own discoveries still open. **`WI-0085`:** no connector records a measured event impact,
so nothing the platform ingested could reach the notification threshold, and only a fixture writing impacts directly
could prove that half of `WI-0029`. That gap is closed without letting anything invent an opinion about what an event
means:

- **`EventReactionMeasurer`** (pure) measures the reaction an event's date divides the recorded sessions into: a
  sixty-session baseline (twenty minimum), a five-session reaction window, the baseline's mean daily drift subtracted
  from the raw move, two points per percent of abnormal return against a 12.5 % full band, capped at one band
  (`DEC-047`).
- **`EventImpactService.MeasureReactionAsync`** applies it only when all three recorded impacts are zero — a recorded
  movement is evidence and always wins — and carries the measurement into the recalibration's rationale, so the row
  says whether the numbers were recorded or measured. Industry events stay unmeasured by design: a macro observation's
  effect is on the sector, and one ticker's move after it is at least as likely to be that company's own news.
- **`IEventRecalibrationRepository.GetReactionBarsAsync`** reads only the bounded window around the event date.

- **`WI-0073`:** the runner that produces every number in this record lived in `%TEMP%`, so a clean clone had no way to
  run the suites at all and no recorded number could be reproduced. It is repository code now —
  `tools/piq-test-runner/` plus `tools/Run-PiqTests.ps1` — deliberately outside `PIQ.slnx`, with a real `-Filter`, a
  refusal to run a suite that was not built for the configuration asked for, and the assembly's build time in the
  summary (`DEC-050`).
- **`WI-0079`:** a macro observation ingested for a second opportunity recorded nothing at all — silently, with the
  run reporting a complete ingestion — because the industry event's fingerprint was built from the series and the
  date but not from its owner, and `ConnectorIngestionRecords.Fingerprint` is unique. An industry event's natural key
  now names the owning opportunity (`DEC-049`), so a second opportunity records its own row while a replay for the
  same opportunity still writes nothing. `MacroIngestionSharingTests` (2) prove both halves, and the first fails with
  `CanonicalRowsInserted = 0` against the pre-fix key.
- **`WI-0080`:** the `jsonb` event metadata the ingestion writes had no reader outside the process. `GET
  /api/events/metadata` now serves it by opportunity, by class and by a validated `contains` containment predicate, and
  returns the payload as JSON with an explicit `payloadParsed` flag so a malformed row is reported rather than failing
  the list (`DEC-051`).
- **`WI-0081`:** expectation governance read a record the platform could not produce, so the fixtures wrote the very
  facts the analysis was supposed to explain. `POST /api/opportunities/{id}/expectations` (`Thesis.Modify`) records the
  measure and the value — the platform supplies the instant, the open status and the empty outcome — and answers a
  repeat of an unresolved expectation with the row that already holds it, because a duplicate would move the anchor the
  scenarios are centred on (`DEC-052`).
- **`WI-0083`:** a stored scenario assessment could not name the measure it analysed — the value existed in the
  calculator and was dropped at the persistence boundary. The row now carries `ExpectationType` (`DEC-053`), with an
  empty default for rows written before it: an older row's measure is unknown, and guessing it would be a column
  pretending to be evidence.
- **`WI-0089`:** nothing recorded what actually happened to an expectation, so the resolved half of governance was
  fixture-fed. `POST /api/opportunities/{id}/expectations/{expectationId}/outcome` records the realised value and
  derives the variance and the status; a retry of the same value is a no-op and a different value is refused, because
  a recorded outcome is history and the correction trail does not exist yet (`DEC-054`).
- **`WI-0086`:** an industry event was unreachable over HTTP at all — its table is keyed by `int IDENTITY`
  while the recalibration surface is `Guid`-shaped, so the corporate route could only answer `404`. The two tables now
  have a route each: `POST /api/events/industry/{id:int}/recalibrate` runs the same pipeline for an industry event,
  and the corporate route's summary says which route addresses which key. `EventIntelligenceEndpointTests` asserts
  all five routes from endpoint metadata; `IndustryEventRouteTests` recalibrates a recorded `Regulatory` event over
  HTTP — magnitude 0, the recorded `Negative` kept, no adjustments, no notification — and proves both `404`s. The
  deeper identity unification is `PROPOSED` as `WI-0088`.

Gate at the refinement's close: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **275 passed /
0 failed**; integration **97 passed / 0 failed**; seam **7 checks passed, exit 0**. `EventReactionMeasurerTests` (8) pin
the refusals and the arithmetic; `EventReactionMeasurementTests` (2) prove the whole path — ingested bars, a filing
recorded exactly as the SEC reader records one, and a `Critical` notification at magnitude 80 — with no test-written
impact. Claim-by-claim evidence: `docs/validation/validation-index.md` § *Refinement · `WI-0073`, `WI-0079`, `WI-0080`, `WI-0081`, `WI-0083`, `WI-0085`, `WI-0086`, `WI-0089`*.

The seven discoveries that remain stay `PROPOSED`; `WI-0073`, `WI-0079`, `WI-0085` and `WI-0086` are `DONE` in the backlog,
each with its acceptance criteria rewritten to describe what was actually built.

## Next

`Session: Stage-1-Wave-1.5` — wave range `WAVE-1.5` · item range `WI-0030` … `WI-0034` · next item `WI-0030`
(`Microsoft Agent Framework infrastructure & in-process Channels`, `PROPOSED` until the session opens it). The seed is
`docs/handoff/Wave-1-5-Kickoff.md`. The agent layer is where the guardrail stops being a slogan: an agent may explain
a number, never set one, and `DEC-046` keeps the runtime itself an open, reversible decision until a human records it.