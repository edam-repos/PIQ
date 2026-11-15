# PIQ-05 · Canonical Data Model — Relational Persistence

*Architecture Markdown derived from `docs/overview/PIQ 05 Canonical Data Model.docx`*  
*Delivered by `WAVE-1.1` · Work Items `WI-0005` (mappings) and `WI-0006` (InitialCreate migration)*

---

## 1. Principle

PIQ 05 is the authoritative schema. `WI-0002` implemented it as C# contracts with **no modification**;
`WI-0005` maps those contracts to SQL Server without adding, renaming or removing a canonical property.

Because PIQ 05 assigns identifiers to only four contracts (`OpportunityItem`, `FinancialPeriod`,
`InvestmentThesis`, `KnowledgeArtifact`), every other entity receives a **shadow surrogate key** (`DEC-006`).
The key exists only in the persistence model — never in the canonical contracts — which is enforced by
`SqlServerModelTests.CanonicalContracts_RemainFreeOfSurrogateKeys`.

```
Canonical contract (PIQ 05, unchanged)  ←→  EF Core mapping (shadow keys, FKs, indexes, precision)
```

---

## 2. Table Map

| Table | Canonical type | Key | Relationship to opportunity |
| :--- | :--- | :--- | :--- |
| `Opportunities` | `OpportunityItem` | `OpportunityId` (PK, caller-assigned) | aggregate root |
| `SecurityIdentities` | `SecurityIdentity` | `OpportunityId` (owned 1:1) | required, cascade |
| `CompanyProfiles` | `CompanyProfile` | `OpportunityId` (owned 1:1) | required, cascade |
| `CompanyProducts` | `ProductLine` | owned collection (shadow `Id`) | required, cascade |
| `CompanyServices` | `ServiceLine` | owned collection (shadow `Id`) | required, cascade |
| `IndustryProfiles` | `IndustryProfile` | `OpportunityId` (owned 1:1) | required, cascade |
| `IndustryTrends` | `IndustryTrend` | owned collection (shadow `Id`) | required, cascade |
| `IndustryRisks` | `IndustryRisk` | owned collection (shadow `Id`) | required, cascade |
| `IndustryEvents` | `IndustryEvent` | owned collection (shadow `Id`) | required, cascade |
| `OpportunityMetrics` | `OpportunityMetrics` | `OpportunityId` (owned 1:1) | required, cascade |
| `InvestmentTheses` | `InvestmentThesis` | `ThesisId` (PK) + unique FK `OpportunityId` | one thesis per opportunity |
| `ThesisAssumptions` | `Assumption` | owned collection of thesis | required, cascade |
| `ThesisRiskFactors` | `RiskFactor` | owned collection of thesis | required, cascade |
| `ThesisCatalysts` | `Catalyst` | owned collection of thesis | required, cascade |
| `FinancialPeriods` | `FinancialPeriod` | `FinancialPeriodId` (PK) | required, cascade |
| `SegmentPerformances` | `SegmentPerformance` | shadow `Id` (PK) | required, cascade |
| `ConsensusPeriods` | `ConsensusPeriod` | shadow `Id` (PK) | required, cascade |
| `EarningsIntelligence` | `EarningsIntelligence` | shadow `Id` (PK) | required, cascade |
| `MarketStatistics` | `MarketStatistics` | shadow `Id` (PK) | required, cascade, **unique per opportunity** |
| `TradeBars` | `TradeBar` | shadow `Id` (PK) | required, cascade |
| `OptionContracts` | `OptionContract` | shadow `Id` (PK) | required, cascade |
| `CorporateEvents` | `CorporateEvent` | shadow `Id` (PK) | required, cascade |
| `NewsItems` | `NewsItem` | shadow `Id` (PK) | required, cascade |
| `PerformanceRecords` | `PerformanceRecord` | shadow `Id` (PK) | required, cascade |
| `ExpectationRecords` | `ExpectationRecord` | shadow `Id` (PK) | required, cascade |
| `KnowledgeArtifacts` | `KnowledgeArtifact` | `ArtifactId` (PK) | required, cascade |

`SegmentPerformance`, `EarningsIntelligence` and `MarketStatistics` are not referenced by any
`OpportunityItem` collection in PIQ 05, so they are related by foreign key only (no navigation collection
was invented on the canonical root).

---

## 3. Natural-Key Uniqueness (9 unique indexes)

| Table | Unique key | Rationale |
| :--- | :--- | :--- |
| `SecurityIdentities` | `Symbol` | "Every opportunity shall have a single authoritative identity" |
| `InvestmentTheses` | `OpportunityId` | One living thesis per opportunity |
| `FinancialPeriods` | `(OpportunityId, PeriodEndDate)` | One statement per period |
| `ConsensusPeriods` | `(OpportunityId, ForecastPeriod)` | One consensus per forecast period |
| `EarningsIntelligence` | `(OpportunityId, EarningsDate)` | One earnings event per date |
| `MarketStatistics` | `OpportunityId` | Statistics are a snapshot, not a history |
| `TradeBars` | `(OpportunityId, TradingDate)` | One bar per trading day |
| `OptionContracts` | `(OpportunityId, ContractId)` | Provider contract id is re-usable across symbols |
| `PerformanceRecords` | `(OpportunityId, MeasurementDate)` | One attribution record per measurement date |

Supporting (non-unique) indexes: `(OpportunityId, EventDate)`, `(OpportunityId, PublishedDate)`,
`(OpportunityId, CreatedDate)`, `Sector`, `Sentiment`, `Status`, `ImpactClassification`, `ArtifactType`,
`ThesisHealthScore`, `TradingDate`, `(OpportunityId, ExpirationDate)`, `ExpectedDate`.

---

## 4. Column Conventions

| Concern | Rule |
| :--- | :--- |
| Monetary amounts, prices | `decimal(18,4)` |
| Ratios and sensitivities (beta, P/E, Greeks, IV, Sharpe, split ratio, dividend yield) | `decimal(18,6)` |
| Strings | `nvarchar(256)` unless a shorter code (`32`) or classification (`128`) is declared |
| Long-form text (descriptions, summaries, statements, artifact content) | `nvarchar(max)` |
| Dates | `datetime2` |
| Volumes, open interest | `bigint` |
| Shadow keys | `uniqueidentifier` with SQL Server `newsequentialid()` generation |

`PersistenceConventions` applies the decimal and string defaults automatically and **fails the model test**
if any decimal or string column slips through without explicit sizing.

---

## 5. Migration Evidence

| Item | Value |
| :--- | :--- |
| Migration | `20261114210157_InitialCreate` (`src/PIQ.Infrastructure/Persistence/Migrations`) |
| Context | `SqlServerDbContext` (design-time factory `SqlServerDbContextDesignTimeFactory`) |
| Database | `PIQ_SystemOfRecord` on SQL Server 2025 (localhost,1433) |
| Objects created | 26 tables + `__EFMigrationsHistory`; 25 foreign keys; 9 user unique indexes |
| Integrity probes | orphan insert rejected (FK enforced); duplicate `(OpportunityId, TradingDate)` rejected (unique enforced); insert/read round-trip succeeded; verification transaction rolled back |

**Operational note.** `Open`, `High` and `Close` on `TradeBars` are T-SQL keywords; EF Core quotes them
automatically, but hand-written SQL must bracket them (`[Open]`, `[High]`, `[Close]`).

**Operational note 2.** `Directory.Build.props` must not set `InvariantGlobalization`, because the EF Core
tools fail with "Globalization Invariant Mode is not supported" (`DEC-007`).

---

## 6. Deliberately Not Mapped Here

| Concern | Where it belongs |
| :--- | :--- |
| `tsvector` full-text search, `JSONB` event metadata | PostgreSQL (`WI-0007`, `WI-0008`) |
| Unstructured content, binary filings, transcripts | `Edam.Data.Catalog` (`WI-0009`) |
| Repository / query services, transactional boundaries | `WAVE-1.3` (`WI-0019`, `WI-0020`) |
| Seed or sample market data | Never — PIQ does not fabricate data |

---

## 7. Traceability

```
PIQ 05 Canonical Opportunity Data Model (Knowledge Workspace)
  └── EPIC-102 · FEAT-1021 · WAVE-1.1
       ├── WI-0005  SqlServerDbContext + Fluent mappings → src/PIQ.Infrastructure/Persistence
       ├── WI-0006  InitialCreate migration              → src/PIQ.Infrastructure/Persistence/Migrations
       └── Validation                                    → tests/PIQ.UnitTests/Persistence, docs/validation/validation-index.md
```
