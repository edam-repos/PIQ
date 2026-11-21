#requires -Version 7.0
<#
.SYNOPSIS
    Runs one PIQ test suite through the in-process runner (WI-0073).

.DESCRIPTION
    `dotnet test` cannot start the VSTest host in this Windows session: the testhost is denied the right to watch its
    parent's exit event (Win32Exception (5) at `SetParentProcessExitCallback`), so the run aborts before a single test
    executes. This script reproduces the gate numbers by loading the built suite and invoking every
    [Fact]/[Theory] in process, through `tools/piq-test-runner`.

    It is the only supported entry point for the suites, and it is deliberately the one that builds the runner:
    the runner is not in `PIQ.slnx`, so `dotnet build PIQ.slnx` never builds the thing that runs the gate.

    The suite must already be built in the configuration asked for — build `-c Debug` first, because the runner
    executes `tests/<Suite>/bin/<Configuration>/net10.0` and will otherwise report an older assembly's totals. The
    summary prints the assembly's build timestamp so a stale run is visible instead of silent.

    `.env` is loaded into the process environment before the run: the PostgreSQL connection string carries a
    `${POSTGRES_PASSWORD}` placeholder and the host refuses to start without it.

.EXAMPLE
    pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
    pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
    pwsh -File tools/Run-PiqTests.ps1 -Suite Integration -Filter EventReactionMeasurementTests
#>
[CmdletBinding()]
param(
    [ValidateSet('Unit', 'Integration')]
    [string] $Suite = 'Unit',

    # Case-insensitive substring of `Namespace.Class.Method`; not xUnit's filter expression language.
    [string] $Filter,

    # Must match the configuration the suite was built in.
    [string] $Configuration = 'Debug',

    # Rebuild the runner itself (not the suite).
    [switch] $Rebuild
)

$ErrorActionPreference = 'Stop'

$repo = Split-Path -Parent $PSScriptRoot
$runnerProject = Join-Path $repo 'tools/piq-test-runner/Piq.TestRunner.csproj'
$runner = Join-Path $repo 'tools/piq-test-runner/bin/Release/net10.0/Piq.TestRunner.dll'
$project = if ($Suite -eq 'Unit') { 'PIQ.UnitTests' } else { 'PIQ.IntegrationTests' }
$output = Join-Path $repo ("tests/{0}/bin/{1}/net10.0" -f $project, $Configuration)
$suiteAssembly = Join-Path $output "$project.dll"

if ($Rebuild -or -not (Test-Path -LiteralPath $runner)) {
    Write-Host "building the runner ($runnerProject)" -ForegroundColor DarkGray
    & dotnet build $runnerProject -c Release --nologo -v quiet
    if ($LASTEXITCODE -ne 0) {
        throw "the runner failed to build (exit $LASTEXITCODE)"
    }
}

if (-not (Test-Path -LiteralPath $suiteAssembly)) {
    throw @"
$project has not been built for $Configuration.

    dotnet build tests/$project/$project.csproj -c $Configuration

The runner executes the built suite rather than rebuilding it, so this is the only way to be sure the numbers
belong to the sources you just changed.
"@
}

# .env -> process environment, without overwriting anything already set.
$envFile = Join-Path $repo '.env'
if (Test-Path -LiteralPath $envFile) {
    foreach ($line in Get-Content -LiteralPath $envFile) {
        $trimmed = $line.Trim()
        if (-not $trimmed -or $trimmed.StartsWith('#')) { continue }
        $index = $trimmed.IndexOf('=')
        if ($index -lt 1) { continue }
        $name = $trimmed.Substring(0, $index).Trim()
        $value = $trimmed.Substring($index + 1).Trim().Trim('"')
        if (-not [Environment]::GetEnvironmentVariable($name)) {
            [Environment]::SetEnvironmentVariable($name, $value)
        }
    }
}

# The SQL client's native library is resolved beside the executable, not beside the suite it serves.
$sni = Join-Path $output 'runtimes/win-x64/native/Microsoft.Data.SqlClient.SNI.dll'
if (Test-Path -LiteralPath $sni) {
    Copy-Item -LiteralPath $sni -Destination (Join-Path $output 'Microsoft.Data.SqlClient.SNI.dll') -Force
}

Push-Location $output
try {
    $arguments = @(
        'exec'
        '--depsfile', "$project.deps.json"
        '--runtimeconfig', "$project.runtimeconfig.json"
        $runner
        "$project.dll"
    )
    if ($Filter) { $arguments += $Filter }

    & dotnet @arguments
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
