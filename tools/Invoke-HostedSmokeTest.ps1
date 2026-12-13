#requires -Version 7.0
<#
.SYNOPSIS
    Runs the hosted deployment check and prints each fact as a number (WAVE-3.3, `DEC-122`).

.DESCRIPTION
    `DEC-122` fixed what "deployed" means for this wave: four HTTP facts, the migration counts and the image
    scan — never a running container and never a green build. This script runs the four HTTP facts against a
    hosted group that is already up, seeds one clearly-labelled fixture row into the disposable store and
    prints the status code and body of each claim.

    The claims:

      GET  /health                                  200  the host answers, naming its environment and service
      GET  /api/opportunities          (no token)   401  the application-token checkpoint answers first
      GET  /api/analytics/correlation  (analyst)    403  the capability model: no `Risk.Execute`
      GET  /api/opportunities          (pm)         200  a recorded read returns the seeded row
      GET  /                                        200  the client shell is served from the API's own origin
      GET  /dashboard/{id}                          200  the SPA fallback answers a deep link
      GET  /api/does-not-exist                      404  an unmatched API path stays JSON, never HTML
      GET  (first framework script)                 200  the bundle's own assets load without a credential

    The last four are the client-hosting additions: `DEC-124` (`WAVE-3.3-Refinement`) for the shell, the deep link and
    the JSON 404, and `WAVE-3.6` for the framework asset — the class whose absence stopped the client booting when the
    static-file middleware skipped an unknown extension.

    It fails loudly: a non-zero exit and the failing check named.

    The fixture is not investment data. It is one opportunity whose company name says what it is, inserted
    into a container that `docker compose -f compose.hosted.yaml down -v` destroys (`DEC-118`). A second run
    finds it and inserts nothing.

.EXAMPLE
    pwsh -File tools/Invoke-HostedSmokeTest.ps1
#>
[CmdletBinding()]
param(
    [string] $BaseUrl = 'http://localhost:5100',
    [string] $SorContainer = 'piq-hosted-sor',
    [string] $FixtureSymbol = 'SMOKE-ZZ',
    [string] $FixtureId = '6f0f6d3c-3f5a-4d1e-9d6a-2a7f0f0f0f01',
    [int] $TimeoutSeconds = 90,
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

function Read-DotEnv {
    param([string] $Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "missing $Path — copy .env.example to .env and fill it in (the hosted group reads it, DEC-120)"
    }

    $values = @{}
    foreach ($line in Get-Content -LiteralPath $Path) {
        $trimmed = $line.Trim()
        if ($trimmed.Length -eq 0 -or $trimmed.StartsWith('#')) { continue }
        $separator = $trimmed.IndexOf('=')
        if ($separator -le 0) { continue }
        $values[$trimmed.Substring(0, $separator).Trim()] = $trimmed.Substring($separator + 1).Trim().Trim('"', "'")
    }

    return $values
}

function Invoke-Http {
    param(
        [string] $Uri,
        [string] $ApplicationToken,
        [string] $BearerToken,
        [string] $Method = 'Get',
        [object] $Body
    )

    $headers = @{}
    if ($ApplicationToken) { $headers['X-PIQ-Application-Token'] = $ApplicationToken }
    if ($BearerToken) { $headers['Authorization'] = "Bearer $BearerToken" }

    $arguments = @{
        Uri                = $Uri
        Method             = $Method
        Headers            = $headers
        SkipHttpErrorCheck = $true
        TimeoutSec         = 30
    }

    if ($null -ne $Body) {
        $arguments['ContentType'] = 'application/json'
        $arguments['Body'] = ($Body | ConvertTo-Json -Compress)
    }

    return Invoke-WebRequest @arguments
}

$envValues = Read-DotEnv (Join-Path $RepoRoot '.env')

foreach ($required in @('MSSQL_SA_PASSWORD', 'PIQ_LOCAL_DEV_APPLICATION_TOKEN', 'PIQ_DEV_ANALYST_PASSWORD', 'PIQ_DEV_PM_PASSWORD')) {
    if (-not $envValues.ContainsKey($required) -or [string]::IsNullOrWhiteSpace($envValues[$required])) {
        throw ".env is missing $required (see .env.example)"
    }
}

$applicationToken = $envValues['PIQ_LOCAL_DEV_APPLICATION_TOKEN']

# 0. The host must answer before anything else is meaningful. Poll, because a container needs a moment.
$health = $null
$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    try {
        $candidate = Invoke-Http -Uri "$BaseUrl/health"
        if ($candidate.StatusCode -eq 200) { $health = $candidate; break }
    }
    catch {
        # A container that is still starting refuses the connection; that is not a failure yet.
    }

    Start-Sleep -Seconds 2
}

if ($null -eq $health) {
    Write-Host ("FAIL  {0}/health did not answer 200 within {1}s — is the hosted group up? (docker compose -f compose.hosted.yaml ps)" -f $BaseUrl, $TimeoutSeconds) -ForegroundColor Red
    exit 1
}

$healthBody = $health.Content | ConvertFrom-Json

# 1. The four facts `DEC-122` fixed.
$anonymous = Invoke-Http -Uri "$BaseUrl/api/opportunities"
$anonymousBody = try { $anonymous.Content | ConvertFrom-Json } catch { $null }

# The served client (`DEC-124`): the shell at the root, the SPA fallback for a deep link, a JSON 404 under /api, and
# the first framework script the shell itself references — the asset class whose absence stopped the client booting
# (`WAVE-3.6`).
$shell = Invoke-Http -Uri "$BaseUrl/"
$deepLink = Invoke-Http -Uri "$BaseUrl/dashboard/$FixtureId"
$unknownApi = Invoke-Http -Uri "$BaseUrl/api/does-not-exist"
$frameworkScript = [regex]::Match($shell.Content, '_framework/[^"]+\.js').Value
$asset = if ($frameworkScript) { Invoke-Http -Uri "$BaseUrl/$frameworkScript" } else { $null }
$themeModule = Invoke-Http -Uri "$BaseUrl/js/piq-theme.js"
$sessionModule = Invoke-Http -Uri "$BaseUrl/js/piq-session.js"
$diagnosticsModule = Invoke-Http -Uri "$BaseUrl/js/piq-diagnostics.js"

$analystLogin = Invoke-Http -Method 'Post' -Uri "$BaseUrl/api/security/development-token" -ApplicationToken $applicationToken `
    -Body @{ userName = 'analyst'; password = $envValues['PIQ_DEV_ANALYST_PASSWORD'] }
$analystBody = if ($analystLogin.StatusCode -eq 200) { $analystLogin.Content | ConvertFrom-Json } else { $null }
$analystToken = $analystBody.accessToken

$analystRisk = if ($analystToken) {
    Invoke-Http -Uri "$BaseUrl/api/analytics/correlation?ids=$FixtureId" -ApplicationToken $applicationToken -BearerToken $analystToken
}
else {
    $null
}

# 2. Seed the fixture the recorded read will return. Idempotent: the guard is the symbol's unique index.
$seedSql = @"
SET NOCOUNT ON;
IF NOT EXISTS (SELECT 1 FROM SecurityIdentities WHERE Symbol = N'$FixtureSymbol')
BEGIN
    INSERT INTO Opportunities (OpportunityId) VALUES ('$FixtureId');
    INSERT INTO SecurityIdentities
        (OpportunityId, Symbol, CompanyName, Exchange, AssetType, Sector, Industry, SubIndustry, Country, Currency, IPODate, IsActive)
        VALUES
        ('$FixtureId', N'$FixtureSymbol', N'PIQ deployment check fixture - not investment data', N'NASDAQ', N'Equity',
         N'Technology', N'Software', N'Application Software', N'United States', N'USD', '2010-01-04', 1);
    INSERT INTO CompanyProfiles
        (OpportunityId, BusinessDescription, BusinessModel, MissionStatement, Competitors, RevenueStreams, StrategicAdvantages, StrategicRisks)
        VALUES
        ('$FixtureId', N'', N'', N'', N'[]', N'[]', N'[]', N'[]');
    INSERT INTO IndustryProfiles (OpportunityId, Sector, Industry, IndustrySummary)
        VALUES ('$FixtureId', N'Technology', N'Software', N'');
    INSERT INTO OpportunityMetrics
        (OpportunityId, OpportunityScore, RiskScore, ConfidenceScore, PredictabilityScore, ThesisHealthScore,
         KnowledgeCompletenessScore, EventSensitivityScore, PortfolioImpactScore)
        VALUES ('$FixtureId', 0, 0, 0, 0, 0, 0, 0, 0);
    PRINT 'seeded';
END
ELSE
BEGIN
    PRINT 'present';
END
"@

$seedOutput = $seedSql | & docker exec -i -e "MSSQL_SA_PASSWORD=$($envValues['MSSQL_SA_PASSWORD'])" $SorContainer `
    /bin/bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -d PIQ_SystemOfRecord -b'
$seedExit = $LASTEXITCODE

$pmLogin = Invoke-Http -Method 'Post' -Uri "$BaseUrl/api/security/development-token" -ApplicationToken $applicationToken `
    -Body @{ userName = 'pm'; password = $envValues['PIQ_DEV_PM_PASSWORD'] }
$pmToken = if ($pmLogin.StatusCode -eq 200) { ($pmLogin.Content | ConvertFrom-Json).accessToken } else { $null }

$recordedRead = if ($pmToken) {
    Invoke-Http -Uri "$BaseUrl/api/opportunities?symbol=$FixtureSymbol&includeHidden=true" -ApplicationToken $applicationToken -BearerToken $pmToken
}
else {
    $null
}

$readBody = if ($recordedRead -and $recordedRead.StatusCode -eq 200) { $recordedRead.Content | ConvertFrom-Json } else { $null }

# 3. Report every claim as a number, then fail if one is wrong.
$results = [System.Collections.Generic.List[object]]::new()

function Add-Claim {
    param([string] $Claim, [int] $Expected, [object] $Actual, [string] $Detail)

    $results.Add([pscustomobject]@{
            Claim    = $Claim
            Expected = $Expected
            Actual   = $Actual
            Detail   = $Detail
            Ok       = ($null -ne $Actual -and [int]$Actual -eq $Expected)
        })
}

Add-Claim -Claim 'GET /health' -Expected 200 -Actual $health.StatusCode `
    -Detail ("status={0} environment={1} service={2}" -f $healthBody.status, $healthBody.environment, $healthBody.service)

Add-Claim -Claim 'GET /api/opportunities (no credential)' -Expected 401 -Actual $anonymous.StatusCode `
    -Detail ("title='{0}'" -f $anonymousBody.title)

Add-Claim -Claim 'GET / (client shell)' -Expected 200 -Actual $shell.StatusCode `
    -Detail ("content-type={0} shell={1} same-origin={2} light-default={3}" -f ($shell.Headers['Content-Type'] -join ','), ($shell.Content -match '<div id="app">'), ($shell.Content -match '<base href="/" />'), ($shell.Content -match 'data-theme="light"'))

Add-Claim -Claim 'GET /dashboard/{id} (SPA fallback)' -Expected 200 -Actual $deepLink.StatusCode `
    -Detail ("content-type={0} shell={1}" -f ($deepLink.Headers['Content-Type'] -join ','), ($deepLink.Content -match '<div id="app">'))

Add-Claim -Claim 'GET /api/does-not-exist (never the shell)' -Expected 404 -Actual $unknownApi.StatusCode `
    -Detail ("content-type={0} named={1}" -f ($unknownApi.Headers['Content-Type'] -join ','), ($unknownApi.Content -match 'No API route matches this path'))

Add-Claim -Claim 'GET /js/piq-theme.js (theme module)' -Expected 200 -Actual $themeModule.StatusCode `
    -Detail ("content-type={0}" -f ($themeModule.Headers['Content-Type'] -join ','))

Add-Claim -Claim 'GET /js/piq-session.js (session storage)' -Expected 200 -Actual $sessionModule.StatusCode `
    -Detail ("content-type={0}" -f ($sessionModule.Headers['Content-Type'] -join ','))

Add-Claim -Claim 'GET /js/piq-diagnostics.js (browser diagnostics)' -Expected 200 -Actual $diagnosticsModule.StatusCode `
    -Detail ("content-type={0}" -f ($diagnosticsModule.Headers['Content-Type'] -join ','))

Add-Claim -Claim 'session lifetime (seconds)' -Expected 2592000 -Actual $analystBody.expiresIn `
    -Detail '30 days, so a refresh does not ask again (WAVE-3.8)'

Add-Claim -Claim 'GET (first framework script)' -Expected 200 -Actual $asset.StatusCode `
    -Detail ("{0} content-type={1}" -f $frameworkScript, ($asset.Headers['Content-Type'] -join ','))

Add-Claim -Claim 'GET /api/analytics/correlation (analyst, no Risk.Execute)' -Expected 403 -Actual $analystRisk.StatusCode `
    -Detail 'capability model, not a routing accident (DEC-109)'

Add-Claim -Claim ("POST /api/security/development-token (analyst)") -Expected 200 -Actual $analystLogin.StatusCode `
    -Detail 'the development issuer is enabled (DEC-119)'

Add-Claim -Claim ("seed fixture $FixtureSymbol") -Expected 0 -Actual $seedExit `
    -Detail (($seedOutput | Where-Object { $_ -match 'seeded|present' } | Select-Object -First 1) -join '')

Add-Claim -Claim ("GET /api/opportunities?symbol=$FixtureSymbol (pm)") -Expected 200 -Actual $recordedRead.StatusCode `
    -Detail ("items={0} totalCount={1} symbol={2}" -f @($readBody.items).Count, $readBody.totalCount, $readBody.items[0].symbol)

$failed = @($results | Where-Object { -not $_.Ok })

Write-Host ""
Write-Host "Hosted deployment check — $BaseUrl" -ForegroundColor Cyan
$results | Format-Table -AutoSize Claim, Expected, Actual, Ok, Detail

if ($failed.Count -gt 0) {
    Write-Host ("FAILED: {0} of {1} claims did not hold." -f $failed.Count, $results.Count) -ForegroundColor Red
    exit 1
}

Write-Host ("PASS — {0} claims held. This is the deployment evidence; a running container alone is not (DEC-122)." -f $results.Count) -ForegroundColor Green
exit 0