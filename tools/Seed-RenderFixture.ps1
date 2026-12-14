#requires -Version 7.0
<#
.SYNOPSIS
    Seeds the disposable deployment store with the rows a render check needs, clearly labelled as a fixture
    (`WAVE-3.11`, `DEC-131`).

.DESCRIPTION
    The served client can be proved to paint from an empty state, but the ApexCharts and Plotly panels only exist once
    the platform has recorded something for them to draw (`WI-0170`). This command inserts the minimum recorded rows —
    eight sessions of bars, one performance attribution whose parts reconcile, and six option contracts — into the
    fixture opportunity that the deployment check already owns.

    It is the same posture as `DEC-118`'s fixture: the rows are **not investment data**, their strategy and rationale say
    what they are, and `docker compose -f compose.hosted.yaml down -v` destroys them with the store. Nothing is written
    to a development store, a production store or the system of record on the host: the target is the container named by
    `-SorContainer`, and it refuses to run when that container is absent.

    It is idempotent: every insert is guarded by `NOT EXISTS`, so a second run changes nothing and prints the counts.

.PARAMETER SorContainer
    The system-of-record container of the hosted group. Default `piq-hosted-sor`.

.PARAMETER Symbol
    The fixture opportunity to attach the rows to. Default `AAPL`, the first ticker the hosted group's list returns and therefore the subject tools/Invoke-ClientRenderCheck.ps1 drives its pages from (WI-0279).

.EXAMPLE
    pwsh -File tools/Seed-RenderFixture.ps1
#>
[CmdletBinding()]
param(
    [string] $SorContainer = 'piq-hosted-sor',
    [string] $Symbol = 'AAPL',
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$containers = @(& docker ps --format '{{.Names}}' 2>&1)
if ($containers -notcontains $SorContainer) {
    Write-Host "ABSENT  container '$SorContainer' is not running — start the hosted group first (pwsh -File tools/Start-HostedGroup.ps1)." -ForegroundColor Yellow
    exit 2
}

# Every value is a fixture. The dates are fixed rather than "today" so two runs of the render check draw the same page.
$sql = @"
SET NOCOUNT ON;

DECLARE @opportunityId uniqueidentifier =
    (SELECT TOP 1 OpportunityId FROM SecurityIdentities WHERE Symbol = N'$Symbol');

IF @opportunityId IS NULL
BEGIN
    RAISERROR(N'No opportunity with symbol $Symbol exists. Run tools/Invoke-HostedSmokeTest.ps1 to seed the fixture first.', 16, 1);
    RETURN;
END

-- Eight recorded sessions (weekdays, 2026-08-03 .. 2026-08-12), fixture numbers, not a market.
IF NOT EXISTS (SELECT 1 FROM TradeBars WHERE OpportunityId = @opportunityId)
BEGIN
    INSERT INTO TradeBars (Id, OpportunityId, TradingDate, [Open], [High], [Low], [Close], AdjustedClose, [Volume], Dividend, SplitRatio)
    VALUES
        (NEWID(), @opportunityId, '2026-08-03', 100.00, 101.20,  99.40, 100.80, 100.80, 1040000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-04', 100.80, 102.10, 100.10, 101.60, 101.60,  980000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-05', 101.60, 102.40, 100.70, 101.10, 101.10,  910000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-06', 101.10, 103.30, 101.00, 102.90, 102.90, 1120000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-07', 102.90, 104.20, 102.40, 103.80, 103.80, 1060000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-10', 103.80, 104.60, 102.90, 103.40, 103.40,  870000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-11', 103.40, 105.50, 103.20, 105.10, 105.10, 1210000, 0, 1),
        (NEWID(), @opportunityId, '2026-08-12', 105.10, 106.80, 104.80, 106.50, 106.50, 1330000, 0, 1);
END

-- One recorded fiscal year, fixture numbers, so the valuation panel has a trailing-twelve-month figure, a share count and a
-- free cash flow to compute with (WAVE-4.7, WI-0252). The platform's own arithmetic does the rest: the render check authors the
-- assumption set, records the assessment and the plan through the API, so every fingerprint and price is the platform's.
IF NOT EXISTS (SELECT 1 FROM FinancialPeriods WHERE OpportunityId = @opportunityId)
BEGIN
    INSERT INTO FinancialPeriods
        (FinancialPeriodId, OpportunityId, PeriodEndDate, FiscalQuarter, FiscalYear, Revenue, GrossProfit, GrossMarginPercent,
         OperatingIncome, NetIncome, NetIncomeMarginPercent, EPS, RDExpense, CapEx, FreeCashFlow, COGS, GuidanceGrowthPercent,
         TotalAssets, TotalLiabilities, TotalDebt, CashAndEquivalents, DepreciationAndAmortization, SharesOutstanding, DividendsPerShare)
    VALUES
        (NEWID(), @opportunityId, '2026-06-30', N'FY', N'FY2026', 800, 500, 62.5, 240, 160, 20, 8, 40, 60, 120, 300, 5,
         2000, 900, 300, 200, 20, 20, 1.5);
END

-- WAVE-4.10 (WI-0260): 120 qualifying sessions after the fixture's own, so the price chart has a measured cup-and-handle to
-- draw. The detector reads the most recent 120 sessions, so the shape occupies exactly that window: left rim 100, rounded
-- bottom 88, right rim 100, handle 94.5 and a clearing close 101 on three times the volume.
IF NOT EXISTS (SELECT 1 FROM TradeBars WHERE OpportunityId = @opportunityId AND TradingDate >= '2027-01-01')
BEGIN
    ;WITH numbers AS (SELECT TOP (120) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS i FROM sys.all_objects)
    INSERT INTO TradeBars (Id, OpportunityId, TradingDate, [Open], [High], [Low], [Close], AdjustedClose, [Volume], Dividend, SplitRatio)
    SELECT NEWID(), @opportunityId, DATEADD(day, i, CAST('2027-01-01' AS date)),
        shaped.p, shaped.p, shaped.p, shaped.p, shaped.p,
        CASE WHEN i = 119 THEN 3000000 ELSE 1000000 END,
        0, 1
    FROM (
        SELECT i,
            CASE
                WHEN i = 0 THEN CAST(85 AS decimal(18, 4))
                WHEN i = 10 THEN 100
                WHEN i BETWEEN 50 AND 56 THEN 88 + ((i - 50) * 0.3)
                WHEN i = 100 THEN 100
                WHEN i BETWEEN 101 AND 118 THEN 94.5
                WHEN i = 119 THEN 101
                ELSE 95.5
            END AS p
        FROM numbers) shaped;
END

-- One attribution whose parts reconcile (1.2 + 0.4 + 0.1 = 1.7), so the Apex panel draws bars rather than a warning.
IF NOT EXISTS (SELECT 1 FROM PerformanceRecords WHERE OpportunityId = @opportunityId)
BEGIN
    INSERT INTO PerformanceRecords
        (Id, OpportunityId, MeasurementDate, Strategy, CapitalGainReturn, PremiumIncomeReturn, DividendReturn,
         TotalReturn, SharpeRatio, MaxDrawdown)
    VALUES
        (NEWID(), @opportunityId, '2026-08-12', N'CoveredCall', 1.2, 0.4, 0.1, 1.7, 0.87, 2.4);
END

-- Six recorded contracts: two expirations, three strikes, calls only, so the surface has cells and no gaps.
IF NOT EXISTS (SELECT 1 FROM OptionContracts WHERE OpportunityId = @opportunityId)
BEGIN
    INSERT INTO OptionContracts
        (Id, OpportunityId, ContractId, OptionType, Strike, ExpirationDate, Bid, Ask, LastPrice, Volume, OpenInterest,
         ImpliedVolatility, Delta, Gamma, Theta, Vega, Rho)
    VALUES
        (NEWID(), @opportunityId, N'FIX-C100-20261218', N'Call', 100, '2026-12-18', 8.10, 8.30, 8.20,  540, 1200, 0.24, 0.62, 0.021, -0.041, 0.19, 0.08),
        (NEWID(), @opportunityId, N'FIX-C110-20261218', N'Call', 110, '2026-12-18', 4.20, 4.40, 4.30,  910, 2400, 0.27, 0.39, 0.018, -0.038, 0.26, 0.05),
        (NEWID(), @opportunityId, N'FIX-C120-20261218', N'Call', 120, '2026-12-18', 1.90, 2.05, 1.98, 1300, 3100, 0.30, 0.18, 0.011, -0.024, 0.21, 0.02),
        (NEWID(), @opportunityId, N'FIX-C100-20270115', N'Call', 100, '2027-01-15', 9.60, 9.85, 9.70,  320,  800, 0.26, 0.60, 0.017, -0.033, 0.28, 0.11),
        (NEWID(), @opportunityId, N'FIX-C110-20270115', N'Call', 110, '2027-01-15', 5.70, 5.95, 5.80,  610, 1500, 0.29, 0.41, 0.015, -0.031, 0.33, 0.08),
        (NEWID(), @opportunityId, N'FIX-C120-20270115', N'Call', 120, '2027-01-15', 3.10, 3.30, 3.20,  740, 2100, 0.32, 0.24, 0.012, -0.027, 0.29, 0.05);
END

SELECT 'bars=' + CAST((SELECT COUNT(*) FROM TradeBars WHERE OpportunityId = @opportunityId) AS varchar)
     + ' attributions=' + CAST((SELECT COUNT(*) FROM PerformanceRecords WHERE OpportunityId = @opportunityId) AS varchar)
     + ' contracts=' + CAST((SELECT COUNT(*) FROM OptionContracts WHERE OpportunityId = @opportunityId) AS varchar);
"@

$output = $sql | & docker exec -i $SorContainer /bin/bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -d PIQ_SystemOfRecord -b'
$exit = $LASTEXITCODE

$output | ForEach-Object { Write-Host $_ }

if ($exit -ne 0) {
    Write-Host "FAIL  the render fixture could not be seeded (sqlcmd exit $exit)." -ForegroundColor Red
    exit 1
}

Write-Host "Seeded the render fixture for $Symbol. These rows are a fixture, not investment data (DEC-118)." -ForegroundColor Green
exit 0
