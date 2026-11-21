# PIQ Project Specifications & Technical Baseline

*Version 2.0 · Platform Engineering & Execution Baseline*

---

## 1. Document Purpose & System Context

This document establishes the authoritative technical specifications, target runtime environments, directory layouts, database connection standards, dependency matrix, and CLI execution commands for the **PIQ Investment Intelligence Management (IIM) Platform** (PIQ 00–08).

### 1.1 Placement & Governance
* **Repository Placement**: In the PIQ solution repository, this file MUST be placed at `/docs/project-specifications.md`.
* **Authority**: Per `AGENTS.md` (Section 4, Level 3 Knowledge Workspace), this document governs all implementation choices, framework versions, build toolchains, and environment settings.
* **Non-Goal**: PIQ is an Investment Intelligence Management platform focused on expectation governance, thesis tracking, risk intelligence, and digital investment memory. It is **NOT** a high-frequency trading engine, automated execution bot, or speculative prediction system.

---

## 2. Target Runtime & Framework Baseline

All components of the PIQ platform standardize on a unified Microsoft .NET ecosystem to ensure type safety, high execution performance, and shared domain contracts across client, server, background worker, and agent layers.

### 2.1 Standardized Development Baseline
* **Primary Runtime Baseline**: **.NET 10 LTS** (strictly required across all projects).
* **Language Specification**: **C# 13** (enforcing nullable reference types, file-scoped namespaces, pattern matching, and primary constructors).
* **Development IDE**: **Visual Studio 2022 (v17.12+)** or **Visual Studio 2025 Enterprise / Professional** with .NET 10 Workloads, Entity Framework Core Tools, and Blazor WebAssembly debugging support.
* **Target OS / Deployment Platform**: Cross-platform Linux (Ubuntu 24.04 LTS container/app host) and Microsoft Azure PaaS (Azure App Service, Azure SQL Database, Azure Database for PostgreSQL Flexible Server).

---

## 3. Solution Architecture & Directory Layout

### 3.1 Solution Structure & Project Namespaces
The PIQ solution is structured under the root namespace `PIQ` and divided into cleanly bounded projects following clean architecture principles.

```text
/ (Solution Root)
├── PIQ.slnx                              <-- .NET 10 solution file (SLNX format)
├── Directory.Build.props                 <-- Solution-wide build baseline (C# 13, nullable, warnings as errors)
├── docs/
│   ├── overview/                         <-- Original PIQ 00-08 Word Docs (.docx)
│   ├── project-charter.md
│   ├── project-workplan.md
│   ├── project-specifications.md         <-- THIS FILE
│   ├── high-level-architecture.md
│   ├── solution-roadmap.md
│   ├── risks-and-dependencies.md
│   ├── architecture/                     <-- Architecture Markdown Files (Created on demand)
│   │   ├── PIQ-01-Lifecycle-Platform.md
│   │   ├── PIQ-02-Knowledge-Architecture.md
│   │   ├── PIQ-03-Solution-Architecture.md
│   │   ├── PIQ-04-Technology-Stack.md
│   │   ├── PIQ-05-Canonical-Data-Model.md
│   │   ├── PIQ-06-Connector-Specifications.md
│   │   └── PIQ-07-Data-Gathering-Framework.md
│   ├── backlog/
│   │   └── backlog-index.md
│   ├── validation/
│   │   └── validation-index.md
│   └── handoff/
│       ├── current-handoff.md
│       └── Wave-1.1-Handoff.md
├── src/
│   ├── PIQ.Domain/                       <-- Core Entities, Canonical Model, Domain Services
│   │   ├── Models/                       <-- OpportunityItem, SecurityIdentity, CompanyProfile, etc.
│   │   ├── Interfaces/                   <-- IMarketDataProvider, IFinancialDataProvider, etc.
│   │   └── ValueObjects/                 <-- OpportunityMetrics, ExpectationRecord, etc.
│   ├── PIQ.Infrastructure/               <-- Data Access, EF Core, PostgreSQL, External Connectors
│   │   ├── Persistence/                  <-- SqlServerDbContext, PostgreSqlDbContext
│   │   ├── Connectors/                   <-- Yahoo, Finnhub, SEC, FRED, News RSS
│   │   └── Security/                     <-- DefaultSecurityProvider, Entra ID integration
│   ├── PIQ.AgentEngine/                  <-- Microsoft Agent Framework Orchestration
│   │   ├── Agents/                       <-- 8 Specialized Agents (ThesisGuardian, RiskAnalyst, etc.)
│   │   └── Channels/                     <-- Native .NET System.Threading.Channels
│   ├── PIQ.Application/                  <-- Business Logic, Use Cases, Hangfire Jobs, Handlers
│   ├── PIQ.WebAPI/                       <-- ASP.NET Core REST API Endpoints & Auth Middleware
│   └── PIQ.Client.Wasm/                  <-- Blazor WASM Client SPA (MudBlazor + Tailwind CSS)
├── tests/
│   ├── PIQ.UnitTests/                    <-- Domain, security and model contract unit tests
│   └── PIQ.IntegrationTests/             <-- Web API host and security pipeline integration tests
└── ../Edam/src/Edam.Data.Catalog/        <-- Existing External Unstructured Content Catalog
```

---

## 4. Data Infrastructure & Connection Standards

PIQ employs a hybrid database strategy separating structured transactional records from high-speed text search and schema-less event metadata.

### 4.1 Relational System of Record (Microsoft SQL Server)
* **Role**: Authoritative persistence for Canonical Opportunity Items, Security Identity master data, Financial Statements, Segment Performance, Investment Thesis lifecycle state, and Expectation Records.
* **ORM**: **Entity Framework Core 10** (Code-First Migrations).
* **Connection String Key**: `ConnectionStrings:SqlServerConnection`
* **Local Dev Connection Template**:
  `Server=localhost,1433;Database=PIQ_SystemOfRecord;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;`

### 4.2 Search & Metadata Engine (PostgreSQL `tsvector` & `JSONB`)
* **Role**: High-speed full-text search across earnings transcripts, SEC filing text, and news articles via `tsvector`; schema-less storage for dynamic market event payloads via `JSONB`.
* **Connection String Key**: `ConnectionStrings:PostgreSqlConnection`
* **Local Dev Connection Template**:
  `Host=localhost;Port=5432;Database=piq_digital_memory;Username=postgres;Password=${POSTGRES_PASSWORD};`

### 4.3 Unstructured Content Catalog (`Edam.Data.Catalog`)
* **Role**: Storage for raw PDF filings, earnings transcripts, binary office documents, and AI-generated markdown reports.
* **Reference Path**: `../Edam/src/Edam.Data.Catalog`
* **Interfaces Used**: `ICatalogStore`, `IContentStore`, `ICatalogService`.

---

## 5. Agent Engine & In-Process Communication

### 5.1 Agent Framework Standard
* **Framework**: **Microsoft Agent Framework** (.NET 10).
* **Specialized Agent Roles**:
  1. **Opportunity Analyst Agent**: Setup identification and scoring.
  2. **Thesis Guardian Agent**: Audits active thesis assumptions against new fundamentals.
  3. **Risk Analyst Agent**: Position, portfolio, and Greeks/volatility risk assessment.
  4. **News Analyst Agent**: Sentiment analysis and news event extraction.
  5. **Industry Analyst Agent**: Sector trends and macroeconomic context.
  6. **Event Analyst Agent**: Maps corporate/macro events to expectation impacts.
  7. **Performance Analyst Agent**: Decomposes total returns (capital, premium, dividend).
  8. **Historian Agent**: Searches Digital Investment Memory for historical analogues.

### 5.2 Phase 1 Messaging Baseline
* **In-Process Communication**: Asynchronous C# interfaces and native `.NET System.Threading.Channels`.
* **Deferred Infrastructure**: MassTransit, RabbitMQ, ML.NET, and Docker/AKS are explicitly deferred to Phase 2/3.

---

## 6. Data Acquisition & Free-Tier Vendor Pipeline

All data ingestion MUST be routed through provider-agnostic C# interfaces (`IMarketDataProvider`, `IFinancialDataProvider`, `INewsProvider`, `IMacroDataProvider`) and normalized into the `OpportunityItem` canonical model before persistence.

| Vendor / Connector | Target Data Stream | Free-Tier Parameters & Rate Limits | Ingestion Mode |
| :--- | :--- | :--- | :--- |
| **Yahoo Connector** | Historical prices & intraday quotes | Public endpoints / `yfinance` feeds | Active / Passive |
| **Finnhub Connector** | Real-time quotes & company news | Free API key (Max 60 requests/min) | Active / Passive |
| **SEC EDGAR Connector** | 10-K / 10-Q filings & filings index | Public API (Max 10 req/sec; compliant `User-Agent`) | Passive (Scheduled) |
| **FRED Connector** | Macro indicators (rates, CPI, GDP) | Free API key (Max 1,200 requests/min) | Passive (Scheduled) |
| **News RSS Connector** | Financial press releases & news feeds | Public RSS feeds aggregated via Hangfire | Passive (Scheduled) |

---

## 7. Presentation Layer Specifications

* **Client Engine**: **Blazor WebAssembly (WASM)** running natively in the browser.
* **Component System**: **MudBlazor (v7.0+)** for layout drawers, data tables, dialogs, and form components.
* **Styling Framework**: **Tailwind CSS (v3.4+)** for custom utility styling and dark-mode analyst workbenches.
* **Visualization Libraries** (dual charting stack, per `backlog-index.md` revision 2.0 and PIQ 08 Category C):
  * **ApexCharts for Blazor**: KPI cards, return attribution breakdowns, and aggregate dashboards.
  * **TradingView Lightweight Charts**: Candlestick price series, volume profile, and moving averages.
  * **Plotly**: Volatility surfaces, risk heatmaps, and scenario distribution curves.
  * **Mermaid**: Thesis dependency trees and event-to-expectation flowcharts.

---

## 8. CLI Build, Test, & Execution Commands

Developer and AI Coder Agents MUST use the following standardized CLI commands for verification:

### 8.1 Build & Solution Compilation
```bash
# Clean solution
dotnet clean PIQ.slnx

# Restore dependencies
dotnet restore PIQ.slnx

# Build solution in Debug configuration
dotnet build PIQ.slnx --configuration Debug

# Build solution in Release configuration
dotnet build PIQ.slnx --configuration Release --no-restore
```

> **Note**: `PIQ.slnx` is the canonical solution file (the .NET 10 SLNX format). Every command in this
> section targets `PIQ.slnx`; a bare `dotnet build` or `dotnet test` from the repository root resolves
> the same solution.

### 8.2 Database Migrations (EF Core & PostgreSQL)
```bash
# Add new SQL Server EF Core Migration
dotnet ef migrations add <MigrationName> --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext

# Apply EF Core Migrations to SQL Server
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext

# Execute PostgreSQL tsvector setup script
psql -h localhost -U postgres -d piq_digital_memory -f src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql
```

### 8.3 Testing & Quality Gate Execution

`dotnet test` cannot start the VSTest host on this platform session: the testhost is denied the right to watch its
parent's exit event (`Win32Exception (5)` at `SetParentProcessExitCallback`) and aborts before running a test. The
supported gate is the in-process runner in `tools/` (`WI-0073`, `DEC-050`); it executes the *built* suite, so build the
configuration first and read the build timestamp the summary prints.

```bash
# Build for the configuration you are about to measure
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug

# Run all unit tests
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit

# Run integration tests (compose group: piq-postgres, piq-catalog-mssql)
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration

# Narrow a run while iterating; the summary reports how many tests the filter excluded
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration -Filter EventReactionMeasurementTests
```

`dotnet test PIQ.slnx --collect:"XPlat Code Coverage"` remains the intended command on a platform where VSTest can start;
until then, code coverage is not part of the gate.

### 8.4 Application Execution
```bash
# Run Web API backend service
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj

# Run Blazor WASM client
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj
```

---

## 9. Definition of Done & Session Exit Rules

Per `AGENTS.md` (Section 9 - Traceability, Quality Gates, & Definition of Done), no work item is complete until the following criteria pass:
1. Code compiles on .NET 10 with zero warnings or errors.
2. All unit and integration tests pass cleanly.
3. Canonical entities persist to SQL Server via EF Core and full-text search indexes operate in PostgreSQL.
4. `current-handoff.md` and the active **Wave Handoff Record** (`/docs/handoff/Wave-<Stage#>-<Wave#>.md`) are updated.
