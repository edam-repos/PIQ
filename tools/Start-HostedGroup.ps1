#requires -Version 7.0
<#
.SYNOPSIS
    Brings the whole PIQ deployment check up in the one order that works (WAVE-3.4, `DEC-125`).

.DESCRIPTION
    The hosted group joins the development group's network and its API points at the development search, catalog and
    broker, so the order is not optional:

      1. the development group (postgres, catalog-mssql, rabbitmq) and its healthchecks;
      2. the PostgreSQL tsvector schema, if this volume does not carry it yet;
      3. the image (`tools/Build-PiqImage.ps1` — both publishes staged into one runtime image);
      4. the system of record container, then the repository's migrations against it;
      5. the API, then `/health`;
      6. the deployment check (`tools/Invoke-HostedSmokeTest.ps1`, nine claims), unless `-SkipSmoke`.

    It is idempotent: every step either finds its state already true or converges to it, the migration is a no-op once
    applied, and the smoke test seeds nothing twice. Re-running it is the supported way to recover a half-started group.

    What it deliberately does not do: it creates no cloud resource, pushes no image, and changes no topology. The hosted
    group still borrows the development search, catalog and broker; the startup log now names those bindings
    (`WI-0166`) and the boundary is `WI-0158`'s.

.EXAMPLE
    pwsh -File tools/Start-HostedGroup.ps1

.EXAMPLE
    pwsh -File tools/Start-HostedGroup.ps1 -SkipSmoke
#>
[CmdletBinding()]
param(
    [string] $BaseUrl = 'http://localhost:5100',
    [int] $TimeoutSeconds = 240,
    [switch] $SkipSmoke,
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$devCompose = Join-Path $RepoRoot 'compose.yaml'
$hostedCompose = Join-Path $RepoRoot 'compose.hosted.yaml'
$buildScript = Join-Path $RepoRoot 'tools/Build-PiqImage.ps1'
$smokeScript = Join-Path $RepoRoot 'tools/Invoke-HostedSmokeTest.ps1'
$tsvectorScript = Join-Path $RepoRoot 'src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql'
$infrastructureProject = Join-Path $RepoRoot 'src/PIQ.Infrastructure/PIQ.Infrastructure.csproj'
$startupProject = Join-Path $RepoRoot 'src/PIQ.WebAPI/PIQ.WebAPI.csproj'

foreach ($required in @($devCompose, $hostedCompose, $buildScript, $smokeScript, $tsvectorScript)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "missing: $required" }
}

function Read-DotEnv {
    param([string] $Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "missing $Path — copy .env.example to .env and fill it in (both groups read it, DEC-120)"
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

function Wait-Until {
    param([string] $Description, [scriptblock] $Condition, [int] $Seconds = $TimeoutSeconds)

    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if (& $Condition) {
            Write-Host ("  ready    {0}" -f $Description) -ForegroundColor Green
            return
        }

        Start-Sleep -Seconds 3
    }

    throw "timed out after ${Seconds}s waiting for $Description"
}

function Get-ComposeStates {
    param([string] $ComposeFile)

    $states = @{}
    foreach ($line in (& docker compose -f $ComposeFile ps --format '{{.Service}}|{{.State}}|{{.Health}}')) {
        $parts = $line -split '\|'
        if ($parts.Count -ge 2) { $states[$parts[0]] = $parts[1..($parts.Count - 1)] -join '|' }
    }

    return $states
}

function Test-Healthy {
    param([string] $ComposeFile, [string[]] $Services)

    $states = Get-ComposeStates $ComposeFile
    foreach ($service in $Services) {
        if (-not $states.ContainsKey($service) -or $states[$service] -notmatch 'running\|healthy') { return $false }
    }

    return $true
}

$envValues = Read-DotEnv (Join-Path $RepoRoot '.env')
$postgresUser = if ($envValues['POSTGRES_USER']) { $envValues['POSTGRES_USER'] } else { 'postgres' }
$postgresDb = if ($envValues['POSTGRES_DB']) { $envValues['POSTGRES_DB'] } else { 'piq_digital_memory' }

# 1. The development group, whose network and services the hosted group borrows.
Write-Host "1/6  development group" -ForegroundColor Cyan
& docker compose -f $devCompose up -d
if ($LASTEXITCODE -ne 0) { throw "docker compose up failed for the development group" }

Wait-Until 'postgres, catalog-mssql and rabbitmq are healthy' { Test-Healthy $devCompose @('postgres', 'catalog-mssql', 'rabbitmq') }

# 2. The tsvector schema is per volume and idempotent: apply it only when this volume has never carried it.
Write-Host "2/6  PostgreSQL search schema" -ForegroundColor Cyan
$schemaPresent = ((& docker exec piq-postgres psql -U $postgresUser -d $postgresDb -tAc `
        "SELECT to_regclass('public.knowledge_search') IS NOT NULL") -join '').Trim() -eq 't'
if ($schemaPresent) {
    Write-Host '  ready    knowledge_search is present' -ForegroundColor Green
}
else {
    Get-Content -LiteralPath $tsvectorScript -Raw |
        & docker exec -i piq-postgres psql -U $postgresUser -d $postgresDb -v ON_ERROR_STOP=1
    if ($LASTEXITCODE -ne 0) { throw 'the PostgreSQL schema script failed' }
    Write-Host '  ready    knowledge_search created' -ForegroundColor Green
}

# 3. The image: both publishes staged into one runtime image.
Write-Host "3/6  image" -ForegroundColor Cyan
& pwsh -NoProfile -File $buildScript
if ($LASTEXITCODE -ne 0) { throw 'the image build failed' }

# 4. The store first, then the schema it is going to hold.
Write-Host "4/6  system of record and migrations" -ForegroundColor Cyan
& docker compose -f $hostedCompose up -d system-of-record
if ($LASTEXITCODE -ne 0) { throw 'the system-of-record container did not start' }

Wait-Until 'the hosted system of record is healthy' { Test-Healthy $hostedCompose @('system-of-record') }

$previousConnection = $env:PIQ_SQLSERVER_CONNECTION
$env:PIQ_SQLSERVER_CONNECTION =
    "Server=localhost,1435;Database=PIQ_SystemOfRecord;User Id=sa;Password=$($envValues['MSSQL_SA_PASSWORD']);TrustServerCertificate=True;Encrypt=True;"

try {
    & dotnet ef database update --project $infrastructureProject --startup-project $startupProject --context SqlServerDbContext
    if ($LASTEXITCODE -ne 0) { throw 'dotnet ef database update failed' }
}
finally {
    if ($null -eq $previousConnection) { Remove-Item Env:PIQ_SQLSERVER_CONNECTION -ErrorAction SilentlyContinue }
    else { $env:PIQ_SQLSERVER_CONNECTION = $previousConnection }
}

# 5. The API, and the one route that needs no credential.
Write-Host "5/6  API" -ForegroundColor Cyan
& docker compose -f $hostedCompose up -d api
if ($LASTEXITCODE -ne 0) { throw 'the API container did not start' }

Wait-Until "/health answers 200 on $BaseUrl" {
    try {
        $response = Invoke-WebRequest -Uri "$BaseUrl/health" -SkipHttpErrorCheck -TimeoutSec 10
        $response.StatusCode -eq 200
    }
    catch {
        $false
    }
}

# 6. The nine claims.
if ($SkipSmoke) {
    Write-Host "6/6  skipped (-SkipSmoke): run pwsh -File tools/Invoke-HostedSmokeTest.ps1" -ForegroundColor Yellow
}
else {
    Write-Host "6/6  deployment check" -ForegroundColor Cyan
    & pwsh -NoProfile -File $smokeScript -BaseUrl $BaseUrl
    if ($LASTEXITCODE -ne 0) { throw 'the hosted deployment check failed' }
}

Write-Host ""
Write-Host 'Hosted group is up.' -ForegroundColor Green
Write-Host "  application  $BaseUrl/          (sign in with the .env application token and analyst/pm credentials)"
Write-Host "  health       $BaseUrl/health"
Write-Host '  destroy it   docker compose -f compose.hosted.yaml down -v   (the fixture store only)'
