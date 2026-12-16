#requires -Version 7.0
<#
.SYNOPSIS
    Proves the client renders: signs in the way the app does, drives the installed browser, asserts the page and records
    a PNG (`WAVE-3.11`, `WI-0096`, `DEC-131`).

.DESCRIPTION
    `DEC-091` refuses a render claim without evidence, and the repository's suites cannot start a browser. This command
    is the instrument `DEC-131` chose: a package-free harness that drives the browser already installed on the machine
    over the DevTools protocol, so "the page paints" becomes an observation with a route, an assertion and a screenshot.

    What it does, in order:

      1. reads `.env` (the application token and one development identity) and asks the running host for a token;
      2. builds the `piq-session` record the client restores (`DEC-128`) and resolves a recorded opportunity from
         `GET /api/opportunities`, so the asserted pages show data rather than an empty store;
      3. finds an installed browser — Chrome, then Edge — and names the paths it searched when it finds none;
      4. runs `client-render-check/check.mjs`, which launches that browser headless with a throwaway profile, seeds the
         session on the app's origin, loads each named route, asserts a DOM fact and captures a PNG;
      5. prints every assertion as a number and exits 0 only when every route rendered and every assertion held.

    Exit codes: **0** every route rendered and passed; **1** a route or assertion failed; **2** no supported browser was
    found (a named absence — never a pass). The screenshots land in `artifacts/render-check/<theme>/`, which is
    git-ignored: the evidence is the command, the printed numbers and the PNG a reviewer can regenerate.

    It is a tool, not a bundle asset. Nothing under `src/` references it and no image carries it (`DEC-131`).

.PARAMETER BaseUrl
    The origin that serves the client and the API. Default `http://localhost:5100` — the image's same-origin bundle
    (`DEC-124`). For the development loop, `http://localhost:5002` with the API at `http://localhost:5100` is not
    supported by one origin: serve the bundle from the API, as the image does.

.PARAMETER Theme
    `light` (the default) or `dark`. The value is seeded into `piq-theme` before the first navigation, so the page is
    proved in that palette rather than toggled after it rendered.

.PARAMETER Identity
    The development identity to sign in as: `analyst` (default), `pm` or `admin`.

.PARAMETER BrowserPath
    An explicit browser executable, for a host whose browser is not in a standard location. A path that does not exist
    is the same named absence as no browser at all: exit 2, never a pass.

.PARAMETER TimeoutSeconds
    How long one route may take to render. The first navigation downloads the WASM bundle, so the default is generous.

.EXAMPLE
    pwsh -File tools/Invoke-ClientRenderCheck.ps1
    pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark
#>
[CmdletBinding()]
param(
    [string] $BaseUrl = 'http://localhost:5100',
    [string] $ApiBaseUrl = '',
    [ValidateSet('light', 'dark')]
    [string] $Theme = 'light',
    [ValidateSet('analyst', 'pm', 'admin')]
    [string] $Identity = 'analyst',
    [string] $BrowserPath = '',
    [int] $TimeoutSeconds = 90,
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

# The client and the API are the same origin when the image serves both (DEC-124). The development loop serves them
# separately (client 5002, API 5100), so the calls this script makes may need their own origin.
if ([string]::IsNullOrWhiteSpace($ApiBaseUrl)) { $ApiBaseUrl = $BaseUrl }
$ApiBaseUrl = $ApiBaseUrl.TrimEnd('/')

function Read-DotEnv {
    param([string] $Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "missing $Path — copy .env.example to .env and fill it in (the development identity reads it)"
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
        [hashtable] $Headers,
        [string] $Method = 'Get',
        [object] $Body
    )

    $arguments = @{
        Uri                = $Uri
        Method             = $Method
        Headers            = $Headers
        SkipHttpErrorCheck = $true
        TimeoutSec         = 30
    }

    if ($null -ne $Body) {
        $arguments['ContentType'] = 'application/json'
        $arguments['Body'] = ($Body | ConvertTo-Json -Compress)
    }

    return Invoke-WebRequest @arguments
}

function Read-ThemeToken {
    # The expected colour is read from the stylesheet, not written here: the palette has one owner (DEC-127), so a
    # token that changes changes both the page and this assertion.
    param([string] $Stylesheet, [string] $Selector, [string] $Name)

    $start = $Stylesheet.IndexOf($Selector, [System.StringComparison]::Ordinal)
    if ($start -lt 0) { throw "the stylesheet has no block for $Selector" }

    $end = $Stylesheet.IndexOf('}', $start)
    $block = $Stylesheet.Substring($start, $end - $start)
    $match = [regex]::Match($block, '(?m)^\s*' + [regex]::Escape($Name) + '\s*:\s*([^;]+);')

    if (-not $match.Success) { throw "the block $Selector does not define $Name" }

    return $match.Groups[1].Value.Trim()
}

function Find-Browser {    # The harness uses the browser the workstation already has (`DEC-131`). An override exists so a CI host can name
    # its own binary without a code change.
    $candidates = @(
        $env:PIQ_RENDER_BROWSER,
        "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
        "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
        "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe",
        "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
        "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
    ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }

    return $null
}

$envValues = Read-DotEnv (Join-Path $RepoRoot '.env')

foreach ($required in @('PIQ_LOCAL_DEV_APPLICATION_TOKEN')) {
    if (-not $envValues.ContainsKey($required) -or [string]::IsNullOrWhiteSpace($envValues[$required])) {
        throw ".env is missing $required (see .env.example)"
    }
}

$identityUpper = $Identity.ToUpperInvariant()
$passwordKey = "PIQ_DEV_${identityUpper}_PASSWORD"

if (-not $envValues.ContainsKey($passwordKey) -or [string]::IsNullOrWhiteSpace($envValues[$passwordKey])) {
    throw ".env is missing $passwordKey (see .env.example)"
}

$browser = if ([string]::IsNullOrWhiteSpace($BrowserPath)) { Find-Browser } else { $BrowserPath }
if ($null -eq $browser -or -not (Test-Path -LiteralPath $browser)) {
    Write-Host "ABSENT  no supported browser was found — this is a named absence, not a pass (DEC-131)." -ForegroundColor Yellow
    Write-Host "        Searched: PIQ_RENDER_BROWSER, then Chrome and Edge under Program Files and LOCALAPPDATA." -ForegroundColor DarkYellow
    if (-not [string]::IsNullOrWhiteSpace($BrowserPath)) { Write-Host "        -BrowserPath named: $BrowserPath" -ForegroundColor DarkYellow }
    exit 2
}

$applicationToken = $envValues['PIQ_LOCAL_DEV_APPLICATION_TOKEN']
$applicationHeaders = @{ 'X-PIQ-Application-Token' = $applicationToken }

# 1. The host must answer. A stopped host is a failure of the precondition, named plainly.
try {
    $health = Invoke-Http -Uri "$ApiBaseUrl/health"
}
catch {
    Write-Host "FAIL  $ApiBaseUrl/health did not answer — start the served client first (pwsh -File tools/Start-HostedGroup.ps1)." -ForegroundColor Red
    exit 1
}

if ($health.StatusCode -ne 200) {
    Write-Host "FAIL  $ApiBaseUrl/health answered $($health.StatusCode), expected 200." -ForegroundColor Red
    exit 1
}

# 2. Sign in the way the client does, and build the record it restores.
$login = Invoke-Http -Method 'Post' -Uri "$ApiBaseUrl/api/security/development-token" -Headers $applicationHeaders `
    -Body @{ userName = $Identity; password = $envValues[$passwordKey] }

if ($login.StatusCode -ne 200) {
    Write-Host "FAIL  POST /api/security/development-token answered $($login.StatusCode) for '$Identity'." -ForegroundColor Red
    exit 1
}

$issued = $login.Content | ConvertFrom-Json
$expiresOnUtc = (Get-Date).ToUniversalTime().AddSeconds([int]$issued.expiresIn).ToString('o')

# The archive routes (WAVE-3.21) need Opportunity.Update, which the analyst does not hold; the one-word account the banner
# shows is the display name's first non-"Development" word (`PiqDisplayName.Short`).
$canArchive = @($issued.capabilities) -contains 'Opportunity.Update'
$canAuthorThesis = @($issued.capabilities) -contains 'Thesis.Modify'
$shortName = (@($issued.name -split '\s+') | Where-Object { $_ -and $_ -ne 'Development' } | Select-Object -First 1)
$shortName = if ($shortName) { $shortName } else { 'Account' }

$session = [ordered]@{
    applicationToken = $applicationToken
    accessToken      = $issued.accessToken
    displayName      = $issued.name
    capabilities     = @($issued.capabilities)
    expiresOnUtc     = $expiresOnUtc
    version          = 1
}

# 3. A recorded opportunity, so the data pages assert recorded content rather than an empty state. The read is the one
#    the client makes; no fixture identifier is hard-coded here.
$authHeaders = @{ 'X-PIQ-Application-Token' = $applicationToken; 'Authorization' = "Bearer $($issued.accessToken)" }
# The charts' evidence needs the seeded fixture (bars, one attribution, six contracts), so the check asks for SMOKE-ZZ
# first and only falls back to whatever row the store holds. The fixture is read WITH archived rows and repaired before it
# is used: a run interrupted between archiving and restoring would otherwise strand it, the fallback would bind another
# row, and the chart routes would fail for a reason that has nothing to do with the page (WAVE-3.21 trap 6).
$fixture = Invoke-Http -Uri "$ApiBaseUrl/api/opportunities?symbol=SMOKE-ZZ&includeArchived=true&includeHidden=true&take=1" -Headers $authHeaders
$fixtureRows = if ($fixture.StatusCode -eq 200) { @(($fixture.Content | ConvertFrom-Json).items) } else { @() }
$fixtureRow = @($fixtureRows) | Where-Object { $_ } | Select-Object -First 1

if ($null -ne $fixtureRow -and $null -ne $fixtureRow.archivedAt) {
    $restoredFixture = Invoke-Http -Method 'Post' -Uri "$ApiBaseUrl/api/opportunities/$($fixtureRow.opportunityId)/restore" -Headers $authHeaders
    if ($restoredFixture.StatusCode -eq 200) {
        Write-Host "  fixture  SMOKE-ZZ was archived; restored it before the run." -ForegroundColor DarkYellow
    }
}

# WAVE-4.13 (WI-0279): the pages' subject is a ticker a READER can see. The check used to prefer the SMOKE-ZZ fixture
# because its bars, attribution and contracts were seeded; the visibility rule now hides that fixture from every page, so
# the subject is the first visible opportunity the list returns, and tools/Seed-RenderFixture.ps1 seeds its evidence there.
$opportunities = Invoke-Http -Uri "$ApiBaseUrl/api/opportunities?take=1" -Headers $authHeaders

$recorded = if ($opportunities.StatusCode -eq 200) { ($opportunities.Content | ConvertFrom-Json).items } else { @() }
$recorded = @($recorded) | Where-Object { $_ } | Select-Object -First 1

if ($null -eq $recorded) {
    Write-Host "FAIL  the store holds no opportunity to render ($ApiBaseUrl/api/opportunities answered $($opportunities.StatusCode))." -ForegroundColor Red
    Write-Host "      The data pages cannot be proved empty-handed; seed the deployment fixture (tools/Invoke-HostedSmokeTest.ps1)." -ForegroundColor DarkYellow
    exit 1
}

$opportunityId = $recorded.opportunityId
$symbol = $recorded.symbol

# WAVE-3.25 (DEC-150): the workbench route needs a thesis to author and to move, so the subject is given one when the store
# has none — and given the assumption the evidence control needs when its thesis carries none (WI-0279: every tracked
# ticker owns an empty thesis from onboarding, so "no thesis" was never the case for a visible subject).
if ($canAuthorThesis) {
    $fixtureThesis = Invoke-Http -Uri "$ApiBaseUrl/api/thesis/$opportunityId" -Headers $authHeaders
    $fixtureAssumptions = if ($fixtureThesis.StatusCode -eq 200) {
        @((($fixtureThesis.Content | ConvertFrom-Json).assumptions) | Where-Object { $_ })
    } else {
        @()
    }

    if ($fixtureThesis.StatusCode -eq 404 -or $fixtureAssumptions.Count -eq 0) {
        $fixtureBody = @{
            opportunityId       = $opportunityId
            thesisStatement     = 'The render fixture thesis: stated so the workbench has something to author and to move.'
            confidenceScore     = 40
            predictabilityScore = 50
            assumptions         = @(@{ statement = 'The render fixture records one assumption so evidence can be recorded for it.'; validationStatus = 'Unverified'; confidenceScore = 55; lastEvaluatedDate = $null })
            risks               = @()
            catalysts           = @()
        }

        $created = Invoke-Http -Method 'Post' -Uri "$ApiBaseUrl/api/thesis" -Headers $authHeaders -Body $fixtureBody
        if ($created.StatusCode -eq 200) {
            Write-Host "  fixture  created the workbench thesis for $symbol." -ForegroundColor DarkYellow
        }
    }
}

# WAVE-3.21 (DEC-146): the archive route archives and then restores the fixture, so a run interrupted between the two
# must never leave SMOKE-ZZ archived — the chart routes need its bars, and a stranded fixture would make the next run
# fail for a reason that has nothing to do with the page. The fixture is repaired through the API before the run and
# again before this script exits; the route's own restore is the evidence, this is the guarantee.
function Restore-RenderFixture {
    $fixture = Invoke-Http -Uri "$ApiBaseUrl/api/opportunities?symbol=SMOKE-ZZ&includeArchived=true&includeHidden=true&take=1" -Headers $authHeaders
    if ($fixture.StatusCode -ne 200) { return }

    $row = @(($fixture.Content | ConvertFrom-Json).items) | Where-Object { $_ } | Select-Object -First 1
    if ($null -eq $row -or $null -eq $row.archivedAt) { return }

    $restored = Invoke-Http -Method 'Post' -Uri "$ApiBaseUrl/api/opportunities/$($row.opportunityId)/restore" -Headers $authHeaders
    if ($restored.StatusCode -eq 200) {
        Write-Host "  fixture  SMOKE-ZZ was archived; restored it so the chart routes keep their evidence." -ForegroundColor DarkYellow
    }
}

Restore-RenderFixture

# The expected chart colour is the token the page itself uses, read from the stylesheet for the theme under test: the
# assertion cannot drift from the palette because it is not written here (DEC-127).
$stylesheet = Get-Content -LiteralPath (Join-Path $RepoRoot 'src/PIQ.Client.Wasm/wwwroot/css/app.css') -Raw
$themeSelector = if ($Theme -eq 'dark') { 'html[data-theme="dark"] {' } else { ':root {' }
$chartText = Read-ThemeToken -Stylesheet $stylesheet -Selector $themeSelector -Name '--piq-chart-text'
$chartGrid = Read-ThemeToken -Stylesheet $stylesheet -Selector $themeSelector -Name '--piq-chart-grid'

# The opposite palette, so a route can toggle the theme after it rendered and assert that the panel moved with it.
$otherSelector = if ($Theme -eq 'dark') { ':root {' } else { 'html[data-theme="dark"] {' }
$otherTheme = if ($Theme -eq 'dark') { 'light' } else { 'dark' }
$otherChartText = Read-ThemeToken -Stylesheet $stylesheet -Selector $otherSelector -Name '--piq-chart-text'

# The settings modal's two theme buttons are Light then Dark, in that order in the markup.
$themeButtonIndex = if ($Theme -eq 'light') { 1 } else { 0 }
$restoreThemeIndex = if ($Theme -eq 'light') { 0 } else { 1 }

# The fixture row the archive routes drive, named by symbol so the route never depends on row order.
$archiveRow = "tbody tr[data-symbol=$symbol]"

# WAVE-4.7 (WI-0252, WI-0290): the valuation panel binds a recorded assessment, the grid derived beside it and a recorded
# plan, so the surface is seeded through the platform's own routes before it is rendered. The statements and bars come from
# tools/Seed-RenderFixture.ps1; nothing here invents a number the platform did not compute, and the plan's prices are the
# recorded weighted value less the authored discounts, rounded the way the platform rounds.
$canAssess = @($issued.capabilities) -contains 'Analytics.Execute'
$valuationRoute = "$ApiBaseUrl/api/opportunities/$opportunityId/valuation"

if ($canAuthorThesis -and $canAssess) {
    $currentSet = Invoke-Http -Uri "$valuationRoute/assumptions" -Headers $authHeaders
    $activeSet = if ($currentSet.StatusCode -eq 200) { ($currentSet.Content | ConvertFrom-Json).active } else { $null }

    if ($null -eq $activeSet) {
        $authorBody = @{
            horizonYears            = 3
            terminalGrowthRate      = 0.025
            marginOfSafety          = 0.20
            preferredEquity         = 0
            intangibles             = 0
            peerMultipleWeight      = 0.4
            discountedCashFlowWeight = 0.4
            dividendDiscountWeight  = 0.2
            scenarios               = @(
                @{ kind = 'Bear'; probability = 0.25; growthRate = 0.02; discountRate = 0.09; peerMultiple = 18.0; dividendGrowthRate = 0.01 }
                @{ kind = 'Base'; probability = 0.50; growthRate = 0.08; discountRate = 0.10; peerMultiple = 22.5; dividendGrowthRate = 0.03 }
                @{ kind = 'Bull'; probability = 0.25; growthRate = 0.15; discountRate = 0.11; peerMultiple = 27.0; dividendGrowthRate = 0.05 }
            )
            peers                   = @(
                @{ symbol = 'YUM'; metric = 'P/E'; multiple = 18.0; source = 'Render fixture peers, FY2026'; asOf = '2026-11-30'; caveat = 'Fixture peer: the company is not tracked here.' }
                @{ symbol = 'QSR'; metric = 'P/E'; multiple = 22.5; source = 'Render fixture peers, FY2026'; asOf = '2026-11-30'; caveat = 'Fixture peer: the company is not tracked here.' }
                @{ symbol = 'WING'; metric = 'P/E'; multiple = 31.25; source = 'Render fixture peers, FY2026'; asOf = '2026-11-30'; caveat = 'Fixture peer: the company is not tracked here.' }
            )
            reason                  = 'Render fixture: authored so the valuation panel has a recorded set to bind (WAVE-4.7).'
        }

        $authored = Invoke-Http -Method 'Post' -Uri "$valuationRoute/assumptions" -Headers $authHeaders -Body $authorBody
        if ($authored.StatusCode -eq 201) {
            Write-Host "  fixture  authored the valuation assumption set for $symbol." -ForegroundColor DarkYellow
        } else {
            Write-Host "  fixture  the valuation assumption set was not authored ($($authored.StatusCode))." -ForegroundColor DarkYellow
        }
    }

    $currentValuation = Invoke-Http -Uri $valuationRoute -Headers $authHeaders
    $assessment = if ($currentValuation.StatusCode -eq 200) { ($currentValuation.Content | ConvertFrom-Json).assessment } else { $null }

    if ($null -eq $assessment) {
        $recordedAssessment = Invoke-Http -Method 'Post' -Uri "$valuationRoute/assessment" -Headers $authHeaders `
            -Body @{ rationale = 'Render fixture: the spectrum the valuation panel draws (WAVE-4.7).' }

        if ($recordedAssessment.StatusCode -eq 201) {
            $assessment = $recordedAssessment.Content | ConvertFrom-Json
            Write-Host "  fixture  recorded assessment $($assessment.assessmentId) for $symbol." -ForegroundColor DarkYellow
        } else {
            Write-Host "  fixture  the assessment was not recorded ($($recordedAssessment.StatusCode)); the panel will show its absence." -ForegroundColor DarkYellow
        }
    }

    # WAVE-4.8 (WI-0254): the comparison reads two recorded rows, so a fresh fixture records a second reading of the same inputs.
    # That pair is the point — the panel says "nothing changed" rather than showing an empty list — and the check records one
    # only when the store holds fewer than two, so repeated runs do not accumulate rows.
    $valuationNow = Invoke-Http -Uri $valuationRoute -Headers $authHeaders
    $comparable = $valuationNow.StatusCode -eq 200 -and ($valuationNow.Content | ConvertFrom-Json).comparison.isComparable

    if (-not $comparable) {
        $secondReading = Invoke-Http -Method 'Post' -Uri "$valuationRoute/assessment" -Headers $authHeaders `
            -Body @{ rationale = 'Render fixture: a second reading of the same inputs, so the comparison has two recorded rows.' }

        if ($secondReading.StatusCode -eq 201) {
            Write-Host "  fixture  recorded a second assessment for $symbol so the comparison has two rows." -ForegroundColor DarkYellow
        }
    }

    $currentPlan = Invoke-Http -Uri "$valuationRoute/plan" -Headers $authHeaders
    $plan = if ($currentPlan.StatusCode -eq 200) { ($currentPlan.Content | ConvertFrom-Json).plan } else { $null }

    if ($null -ne $assessment -and $null -eq $plan -and $null -ne $assessment.weightedValue) {
        $weighted = [decimal]$assessment.weightedValue
        $planBody = @{
            assessmentId = $assessment.assessmentId
            shape        = 'Tranches'
            tranches     = @(
                @{ allocationPercent = 33; price = [decimal]::Round($weighted * 0.8, 4, [System.MidpointRounding]::AwayFromZero); discountPercent = 20 }
                @{ allocationPercent = 33; price = [decimal]::Round($weighted * 0.75, 4, [System.MidpointRounding]::AwayFromZero); discountPercent = 25 }
                @{ allocationPercent = 34; price = [decimal]::Round($weighted * 0.7, 4, [System.MidpointRounding]::AwayFromZero); discountPercent = 30 }
            )
            rationale    = 'Render fixture: the workbook''s three discount tiers with their allocation shares.'
        }

        $recordedPlan = Invoke-Http -Method 'Post' -Uri "$valuationRoute/plan" -Headers $authHeaders -Body $planBody
        if ($recordedPlan.StatusCode -eq 201) {
            Write-Host "  fixture  recorded the staged plan for $symbol." -ForegroundColor DarkYellow
        } else {
            Write-Host "  fixture  the plan was not recorded ($($recordedPlan.StatusCode)); the panel will show its absence." -ForegroundColor DarkYellow
        }
    }
}

$routes = @(
    @{
        name       = 'shell'
        path       = '/'
        waitFor    = '.piq-user-button'
        assertions = @(
            @{ type = 'text'; selector = '.piq-user-button'; contains = $shortName; description = 'the banner shows the one-word account (DEC-139)' }
            @{ type = 'count'; selector = '.piq-nav'; atLeast = 1; description = 'the navigation drawer is in the shell' }
            @{ type = 'count'; selector = '.piq-topbar'; atLeast = 1; description = 'the top app bar is in the shell' }
            @{ type = 'expression'; expression = "(() => { const t = document.querySelector('.piq-topbar'); return t ? /theme/i.test(t.innerText) : 'missing'; })()"; equals = $false; description = 'the top bar carries no theme control (DEC-136)' }
            @{ type = 'expression'; expression = "(() => !document.querySelector('.piq-nav-diagnostics'))()"; equals = $true; description = 'the drawer carries no diagnostics entry (DEC-138)' }
            @{ type = 'expression'; expression = "(() => { const b = document.querySelector('.piq-button-agent'); return b ? b.disabled : 'missing'; })()"; equals = $true; description = 'the agent control is disabled with no selection (DEC-140)' }
            @{ type = 'expression'; expression = "(() => { const p = document.querySelector('.piq-diagnostics'); const t = document.querySelector('.piq-topbar'); if (!p || !t) { return 'missing'; } const r = p.getBoundingClientRect(); const tr = t.getBoundingClientRect(); const right = Math.abs(r.right - window.innerWidth) <= 1 ? 'window-right' : 'gap=' + Math.round(window.innerWidth - r.right); const below = Math.abs(r.top - tr.bottom) <= 1 ? 'below-banner' : 'top=' + Math.round(r.top) + '/' + Math.round(tr.bottom); const tall = Math.abs(r.bottom - window.innerHeight) <= 1 ? 'to-bottom' : 'short'; return right + '|' + below + '|' + tall + '|' + getComputedStyle(p).position; })()"; equals = 'window-right|below-banner|to-bottom|static'; description = 'the diagnostics panel is an in-flow column at the far right, below the banner (DEC-143)' }
            @{ type = 'expression'; expression = "(() => { const b = document.querySelector('.piq-user-button'); if (!b) { return 'missing'; } const r = b.getBoundingClientRect(); const hit = document.elementFromPoint(Math.round(r.left + r.width / 2), Math.round(r.top + r.height / 2)); return hit ? (hit === b || b.contains(hit)) : false; })()"; equals = $true; description = 'the user menu is not covered by the dock' }
            @{ type = 'expression'; expression = "(() => { const l = document.querySelector('.piq-diagnostics-rail-label'); return l ? l.innerText.trim() : 'missing'; })()"; equals = 'Diagnostics'; description = 'the rail says Diagnostics and nothing else (DEC-142)' }
            @{ type = 'expression'; expression = "(() => { const sc = document.querySelector('.piq-main-scroll'); const p = document.querySelector('.piq-diagnostics'); if (!sc || !p) { return 'missing'; } return Math.round(sc.getBoundingClientRect().right) <= Math.round(p.getBoundingClientRect().left) + 1; })()"; equals = $true; description = 'the page content ends left of the dock' }
        )
        then = @{
            action     = "document.querySelector('.piq-diagnostics-toggle').click(); true"
            restore    = "document.querySelector('.piq-diagnostics-toggle').click(); true"
            assertions = @(
                @{ type = 'attribute'; selector = '.piq-diagnostics-toggle'; name = 'aria-expanded'; equals = 'true'; description = 'the reader expands the docked panel' }
                @{ type = 'count'; selector = '.piq-diagnostics-list, .piq-diagnostics-empty'; atLeast = 1; description = 'the expanded panel shows its entries or its empty state' }
                @{ type = 'text'; selector = '.piq-diagnostics-counts'; contains = 'no issues'; description = 'the opened panel reports its status line' }
                @{ type = 'expression'; expression = "(() => { const sc = document.querySelector('.piq-main-scroll'); const p = document.querySelector('.piq-diagnostics'); const t = document.querySelector('.piq-topbar'); if (!sc || !p || !t) { return 'missing'; } const sr = sc.getBoundingClientRect(); const pr = p.getBoundingClientRect(); const tr = t.getBoundingClientRect(); const clear = Math.round(sr.right) <= Math.round(pr.left) + 1; const below = pr.top >= Math.round(tr.bottom) - 1; return clear + '|' + below; })()"; equals = 'true|true'; description = 'the open panel covers neither the page nor the banner' }
            )
        }
    }
    @{
        name       = 'diagnostics'
        path       = '/'
        waitFor    = '.piq-diagnostics-rail'
        assertions = @(
            @{ type = 'count'; selector = '.piq-diagnostics-rail'; atLeast = 1; description = 'the collapsed panel is a rail at the right edge (DEC-138)' }
            @{ type = 'text'; selector = '.piq-diagnostics-rail'; contains = 'Diagnostics'; description = 'the rail names the panel' }
        )
        then = @{
            action     = "document.querySelector('.piq-diagnostics-rail').click(); true"
            restore    = "document.querySelector('.piq-diagnostics-toggle').click(); true"
            assertions = @(
                @{ type = 'attribute'; selector = '.piq-diagnostics-toggle'; name = 'aria-expanded'; equals = 'true'; description = 'the rail opens the panel' }
                @{ type = 'count'; selector = '.piq-diagnostics-list, .piq-diagnostics-empty'; atLeast = 1; description = 'the opened panel shows its entries or its empty state' }
                @{ type = 'text'; selector = '.piq-diagnostics-action'; contains = 'Hide'; description = 'the header offers to hide the panel' }
            )
        }
    }
    @{
        name       = 'settings'
        path       = '/'
        waitFor    = '.piq-nav-settings'
        assertions = @(
            @{ type = 'count'; selector = '.piq-nav-settings'; atLeast = 1; description = 'the drawer holds a Settings entry (DEC-135)' }
            @{ type = 'text'; selector = '.piq-nav-settings'; contains = 'Settings'; description = 'the entry is named Settings' }
        )
        # Opens the modal and chooses the opposite theme, then restores the run's theme and closes. The poll is what makes
        # the two-step interaction deterministic: the modal is rendered by Blazor after the click.
        then = @{
            action     = "new Promise((resolve) => { document.querySelector('.piq-nav-settings').click(); const timer = setInterval(() => { const buttons = document.querySelectorAll('.piq-theme-choice button'); const sources = document.querySelectorAll('.piq-data-source').length; if (buttons.length > 1 && sources > 0) { clearInterval(timer); buttons[$themeButtonIndex].click(); resolve(true); } }, 50); })"
            restore    = "new Promise((resolve) => { const buttons = document.querySelectorAll('.piq-theme-choice button'); buttons[$restoreThemeIndex].click(); document.querySelector('.piq-modal-header button').click(); resolve(true); })"
            assertions = @(
                @{ type = 'count'; selector = '[role="dialog"][aria-modal="true"]'; atLeast = 1; description = 'the settings modal opens' }
                @{ type = 'text'; selector = '.piq-modal'; contains = 'Appearance'; description = 'the modal carries the appearance section' }
                @{ type = 'text'; selector = '.piq-modal'; contains = 'Session'; description = 'the modal carries the session section' }
                @{ type = 'text'; selector = '.piq-modal'; contains = 'About'; description = 'the modal carries the about section' }
                @{ type = 'attribute'; selector = 'html'; name = 'data-theme'; equals = $otherTheme; description = "choosing a theme in the modal applies $otherTheme" }
                @{ type = 'text'; selector = '.piq-modal'; contains = 'Traceability'; description = 'the modal carries the traceability section (DEC-145)' }
                @{ type = 'expression'; expression = "(() => Array.from(document.querySelectorAll('.piq-trace-choice button')).map(b => b.innerText.trim()).join('|'))()"; equals = 'Failures only|Workflow|Verbose'; description = 'the trace level offers exactly three levels, named (DEC-145)' }
                @{ type = 'attribute'; selector = '.piq-trace-choice button:nth-child(1)'; name = 'aria-pressed'; equals = 'true'; description = 'Failures only is the default level' }
                @{ type = 'count'; selector = '.piq-data-source'; atLeast = 2; description = 'the settings modal names the data sources this host can use (WI-0209)' }
                @{ type = 'expression'; expression = "document.querySelector('.piq-refresh-policy')?.getAttribute('data-tier') ?? 'missing'"; equals = 'Developer'; description = 'the settings modal names the refresh tier in force, free by default (DEC-154)' }
                @{ type = 'expression'; expression = "(() => { const el = document.querySelector('[data-provider=sec-edgar]'); const v = el && el.getAttribute('data-configured'); return v === 'true' || v === 'false' ? 'stated' : (v ?? 'missing'); })()"; equals = 'stated'; description = 'the SEC states whether it is configured on this host (WI-0209)' }
                @{ type = 'expression'; expression = "document.querySelector('[data-provider=yahoo]')?.getAttribute('data-configured') ?? 'missing'"; equals = 'true'; description = 'a configured source is shown as configured' }
            )
        }
    }
    @{
        name       = 'settings-trace'
        path       = '/'
        waitFor    = '.piq-nav-settings'
        assertions = @(
            @{ type = 'count'; selector = '.piq-nav-settings'; atLeast = 1; description = 'the drawer still holds Settings' }
        )
        # Chooses Workflow in the modal and waits for the choice to reach both the control and the stored key.
        then = @{
            action     = "new Promise((resolve) => { document.querySelector('.piq-nav-settings').click(); let chosen = false; const timer = setInterval(() => { const buttons = document.querySelectorAll('.piq-trace-choice button'); if (!chosen && buttons.length === 3) { buttons[1].click(); chosen = true; return; } if (chosen && buttons.length === 3 && buttons[1].getAttribute('aria-pressed') === 'true' && localStorage.getItem('piq-trace') === 'workflow') { clearInterval(timer); resolve(true); } }, 50); })"
            restore    = "new Promise((resolve) => { const buttons = document.querySelectorAll('.piq-trace-choice button'); if (buttons.length === 3) { buttons[0].click(); } setTimeout(() => { localStorage.setItem('piq-trace', 'failures'); const close = document.querySelector('.piq-modal-header button'); if (close) { close.click(); } resolve(true); }, 200); })"
            assertions = @(
                @{ type = 'count'; selector = '[role="dialog"][aria-modal="true"]'; atLeast = 1; description = 'the settings modal opens' }
                @{ type = 'attribute'; selector = '.piq-trace-choice button:nth-child(2)'; name = 'aria-pressed'; equals = 'true'; description = 'choosing Workflow marks it selected' }
                @{ type = 'expression'; expression = "localStorage.getItem('piq-trace')"; equals = 'workflow'; description = 'choosing Workflow remembers it under piq-trace' }
            )
        }
    }
    @{
        name       = 'trace'
        path       = '/'
        waitFor    = '.piq-diagnostics-rail'
        # A stored Workflow level is a fresh page load's state: the page reads `piq-trace` during startup, which is what
        # "the choice survives a reload" means. The entries are asserted after the rail is opened.
        storage    = @{ 'piq-trace' = 'workflow' }
        assertions = @(
            @{ type = 'count'; selector = '.piq-diagnostics-rail'; atLeast = 1; description = 'the tray is still a rail at the right edge' }
            @{ type = 'expression'; expression = "(() => { const d = document.querySelector('.piq-diagnostics-dot'); return d ? d.className : 'missing'; })()"; equals = 'piq-diagnostics-dot is-quiet'; description = 'information keeps the severity dot quiet (DEC-145)' }
        )
        then = @{
            action     = "new Promise((resolve) => { document.querySelector('.piq-diagnostics-rail').click(); const timer = setInterval(() => { if (document.querySelectorAll('.piq-diagnostics-entry').length > 0) { clearInterval(timer); resolve(true); } }, 50); })"
            restore    = "new Promise((resolve) => { const hide = document.querySelector('.piq-diagnostics-toggle'); if (hide) { hide.click(); } localStorage.setItem('piq-trace', 'failures'); setTimeout(resolve, 100); })"
            assertions = @(
                @{ type = 'count'; selector = '.piq-diagnostics-entry.is-info'; atLeast = 1; description = 'a Workflow load records the calls it made (DEC-145)' }
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = '/api/opportunities'; description = 'the entry names the route the page called' }
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = 'answered 200'; description = 'the entry carries the status and the elapsed time' }
                @{ type = 'text'; selector = '.piq-diagnostics-counts'; contains = 'no issues'; description = 'information does not become an issue count' }
                @{ type = 'expression'; expression = "(() => Array.from(document.querySelectorAll('.piq-diagnostics-entry')).every(e => e.classList.contains('is-info')))()"; equals = $true; description = 'every recorded entry at Workflow is information, not an issue' }
                @{ type = 'expression'; expression = "(() => Array.from(document.querySelectorAll('.piq-diagnostics-entry')).filter(e => /Navigated to|Opened /.test(e.innerText)).length)()"; equals = 0; description = 'Workflow records no navigation line (DEC-145)' }
            )
        }
    }
    @{
        name       = 'trace-verbose'
        path       = '/'
        waitFor    = '.piq-diagnostics-rail'
        storage    = @{ 'piq-trace' = 'verbose' }
        assertions = @(
            @{ type = 'expression'; expression = "(() => { const d = document.querySelector('.piq-diagnostics-dot'); return d ? d.className : 'missing'; })()"; equals = 'piq-diagnostics-dot is-quiet'; description = 'a verbose page still carries no issue (DEC-145)' }
        )
        then = @{
            action     = "new Promise((resolve) => { document.querySelector('.piq-diagnostics-rail').click(); const timer = setInterval(() => { if (document.querySelectorAll('.piq-diagnostics-entry').length > 0) { clearInterval(timer); resolve(true); } }, 50); })"
            restore    = "new Promise((resolve) => { const hide = document.querySelector('.piq-diagnostics-toggle'); if (hide) { hide.click(); } localStorage.setItem('piq-trace', 'failures'); setTimeout(resolve, 100); })"
            assertions = @(
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = 'Navigation'; description = 'Verbose adds the navigation source (DEC-145)' }
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = 'Opened /'; description = 'Verbose records the location the shell opened on' }
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = 'Restored the stored session'; description = 'Verbose records the session restore' }
                @{ type = 'text'; selector = '.piq-diagnostics-list'; contains = 'answered 200'; description = 'Verbose still records the API calls' }
                @{ type = 'text'; selector = '.piq-diagnostics-counts'; contains = 'no issues'; description = 'the verbose lines are not issue counts' }
                @{ type = 'expression'; expression = "document.querySelectorAll('.piq-diagnostics-entry.is-warning, .piq-diagnostics-entry.is-error').length"; equals = 0; description = 'a healthy verbose page records no issue' }
            )
        }
    }
    @{
        name       = 'opportunities'
        path       = '/'
        waitFor    = 'tbody tr'
        assertions = @(
        @{ type = 'count'; selector = '[data-action=fill-schedule]'; atLeast = 1; description = 'the opportunities page offers the fill schedule as one control, not a panel before it runs (WI-0237)' }
            @{ type = 'count'; selector = '.piq-fill-schedule'; atLeast = 0; atMost = 0; description = 'the schedule does not occupy the working area (the list is the page)' }
            @{ type = 'count'; selector = '[data-action=ticker-groups]'; atLeast = 1; description = 'the group editor is one icon, not a panel (WI-0273)' }
            @{ type = 'count'; selector = '[data-action=group-filter]'; atLeast = 1; description = 'a group can scope the list (WI-0272)' }
            @{ type = 'count'; selector = 'tbody tr'; atLeast = 1; description = 'the list renders recorded rows' }
            @{ type = 'count'; selector = '.piq-table td .piq-badge-label, .piq-table td .piq-status-label'; atLeast = 0; atMost = 0; description = 'no table cell repeats its own column name (WAVE-6.5, WI-0332)' }
            @{ type = 'text'; selector = 'tbody'; contains = $symbol; description = "the list holds $symbol" }
            @{ type = 'expression'; expression = "(() => { const links = Array.from(document.querySelectorAll('.piq-table tbody a[href^=""workbench/thesis/""]')); if (!links.length) { return 'missing'; } const other = links.filter(a => (a.innerText || '').trim() !== 'Thesis'); return other.length === 0 ? 'thesis-only' : ('text=' + other[0].innerText.trim()); })()"; equals = 'thesis-only'; description = 'the Workbench column cell says Thesis, not the column name again (WAVE-6.18, WI-0345)' }
            @{ type = 'count'; selector = '.piq-add-opportunity'; atLeast = 1; description = 'the onboarding form is on the page (DEC-144)' }
            @{ type = 'expression'; expression = "(() => { const row = document.querySelector('.piq-add-opportunity-form'); if (!row) { return 'missing'; } const field = row.querySelector('.piq-field'); const button = row.querySelector('button'); if (!field || !button) { return 'missing parts'; } const control = field.querySelector('input'); if (!control) { return 'no control'; } const cb = control.getBoundingClientRect(); const bb = button.getBoundingClientRect(); const bottom = Math.abs(cb.bottom - bb.bottom); const height = Math.abs(cb.height - bb.height); return (bottom <= 1.5 && height <= 1.5) ? 'aligned' : ('bottom=' + bottom.toFixed(1) + ',height=' + height.toFixed(1)); })()"; equals = 'aligned'; description = 'the Add button sits on the same row as the ticker control, bottom-aligned and the same height (WAVE-6.17, WI-0344)' }
            @{ type = 'text'; selector = '.piq-add-opportunity h2'; contains = 'Track a new opportunity'; description = 'the form names what it does' }
            @{ type = 'count'; selector = '#add-opportunity-symbol'; atLeast = 1; description = 'the symbol field is present' }
        )
        then = @{
            action     = "document.querySelector('.piq-add-opportunity button').click(); true"
            assertions = @(
                @{ type = 'count'; selector = '.piq-add-opportunity [role="alert"]'; atLeast = 1; description = 'an empty symbol is refused before any call' }
                @{ type = 'text'; selector = '.piq-add-opportunity [role="alert"]'; contains = 'Enter a ticker symbol'; description = 'the refusal says what to do' }
            )
        }
    }
    @{
        name       = 'components'
        path       = '/components'
        waitFor    = 'h1'
        assertions = @(
            @{ type = 'text'; selector = 'h1'; contains = 'Category B display components'; description = 'the component gallery renders' }
            @{ type = 'count'; selector = '.piq-panel'; atLeast = 1; description = 'a recorded opportunity is bound' }
        )
    }
    @{
        name       = 'detail'
        path       = "/opportunities/$opportunityId"
        waitFor    = 'h1'
        assertions = @(
            @{ type = 'text'; selector = 'h1'; contains = $symbol; description = "the detail page names $symbol" }
            @{ type = 'count'; selector = '.piq-panel'; atLeast = 1; description = 'the detail zones render' }
            @{ type = 'expression'; expression = "(() => { const c = document.querySelector('.piq-detail-tags'); return c ? getComputedStyle(c).gap : 'missing'; })()"; equals = '8px'; description = 'the detail page action cluster takes the one control gap (WI-0280)' }
        )
    }
    @{
        name       = 'dashboard'
        path       = "/dashboard/$opportunityId"
        waitFor    = '.piq-zone, h1'
        dump       = $true
        # The fixture records no thesis, so GET /api/thesis/{id} answers 404 and the page names that absence. It is a
        # recorded absence, not a broken read, and the route tolerates the browser-level log entry it produces.
        tolerateNetworkErrors = $true
        assertions = @(
        @{ type = 'count'; selector = '[data-action=run-assessment]'; atLeast = 1; description = 'the dashboard offers the assessment that makes the radar report (WI-0234)' }
            @{ type = 'count'; selector = '.apexcharts-canvas'; atLeast = 1; description = 'the ApexCharts attribution panel draws' }
            @{ type = 'colour'; selector = '.apexcharts-text'; property = 'fill'; equals = $chartText; description = "the Apex labels are the $Theme palette text" }
            @{ type = 'colour'; selector = '.apexcharts-gridline'; property = 'stroke'; equals = $chartGrid; description = "the Apex grid is the $Theme palette grid" }
            @{ type = 'attribute'; selector = '[data-role=cup-and-handle-note]'; name = 'data-pattern'; equals = 'true'; description = 'the seeded series measures as a pattern (WAVE-4.10, WI-0260)' }
            @{ type = 'count'; selector = '[data-role=cup-and-handle-overlay]'; atLeast = 1; description = 'the measured geometry is drawn over the recorded bars' }
            @{ type = 'attribute'; selector = '[data-role=cup-and-handle-overlay]'; name = 'data-state'; equals = 'PivotCleared'; description = 'the overlay names the state it drew' }
            @{ type = 'expression'; expression = "(() => { const c = document.querySelector('.piq-actions, .piq-sample-row'); return c ? getComputedStyle(c).gap : 'missing'; })()"; equals = '8px'; description = 'a control cluster is separated by the one spacing token — 0.5rem, 8px at the root size (WI-0269)' }
            @{ type = 'expression'; expression = "(() => { const clusters = Array.from(document.querySelectorAll('.piq-actions, .piq-sample-row')); for (const c of clusters) { const k = Array.from(c.children).filter((n) => n.getBoundingClientRect().width > 0); if (k.length >= 2) { return (k[1].getBoundingClientRect().left - k[0].getBoundingClientRect().right) + 'px'; } } return 'none'; })()"; equals = '8px'; description = 'two controls that follow one another are separated by that token, measured (WI-0269)' }
            @{ type = 'expression'; expression = "(() => { const c = document.querySelector('.piq-actions'); return c ? getComputedStyle(c).marginBlockStart : 'missing'; })()"; equals = '16px'; description = 'a cluster is separated from the content above it by the one block rhythm — 1rem, 16px at the root size (WI-0280)' }
        )
        then = @{
            action     = "import('./js/piq-theme.js').then(module => module.set('$otherTheme'))"
            restore    = "import('./js/piq-theme.js').then(module => module.set('$Theme'))"
            assertions = @(
                @{ type = 'attribute'; selector = 'html'; name = 'data-theme'; equals = $otherTheme; description = "the document is in $otherTheme after the toggle" }
                @{ type = 'count'; selector = '.apexcharts-canvas'; atMost = 1; description = 'one Apex chart remains after the toggle' }
                @{ type = 'colour'; selector = '.apexcharts-text'; property = 'fill'; equals = $otherChartText; description = "the Apex labels repaint after a toggle to $otherTheme" }
            )
        }
    }
    @{
        name       = 'surfaces'
        path       = "/surfaces/$opportunityId"
        waitFor    = 'h1'
        dump       = $true
        tolerateNetworkErrors = $true
        assertions = @(
            @{ type = 'count'; selector = '.plotly'; atLeast = 1; description = 'the Plotly figures draw' }
            @{ type = 'colour'; selector = '.plotly text'; property = 'fill'; equals = $chartText; description = "the Plotly labels are the $Theme palette text" }
        )
        then = @{
            action     = "import('./js/piq-theme.js').then(module => module.set('$otherTheme'))"
            restore    = "import('./js/piq-theme.js').then(module => module.set('$Theme'))"
            assertions = @(
                @{ type = 'attribute'; selector = 'html'; name = 'data-theme'; equals = $otherTheme; description = "the document is in $otherTheme after the toggle" }
                @{ type = 'colour'; selector = '.plotly text'; property = 'fill'; equals = $otherChartText; description = "the Plotly labels repaint after a toggle to $otherTheme" }
            )
        }
    }
)

# WAVE-3.21 (DEC-146): archiving is the platform's "remove" — the ticker leaves the default list, the scheduled jobs stop
# polling it and nothing is deleted — and Restore brings it back with the same identifier. The two routes drive the page's
# own controls: one archives the fixture and observes that it left the list, then restores it; the other re-reads the page
# and observes the restoration. The fixture repair above and below guarantees that an interrupted run cannot strand
# SMOKE-ZZ archived. They need Opportunity.Update, so a run as the analyst names the absence and skips them rather than
# asserting a refusal and calling that the feature.
# WAVE-3.21 (DEC-146) and WAVE-3.22 (DEC-147): archiving is the platform's "remove" — the ticker leaves the default list,
# the scheduled jobs stop polling it and nothing is deleted — and Restore brings it back with the same identifier. The route
# drives the page's own controls with Workflow tracing on, so the archive's calls are recorded and must appear as ONE group
# named for the action, with each call's route on its own row below the message; the restore then closes the action and its
# own group is asserted. The fixture repair above and below guarantees an interrupted run cannot strand SMOKE-ZZ archived.
# They need Opportunity.Update, so a run as the analyst names the absence and skips them rather than asserting a refusal and
# calling that the feature.
$archiveRoutes = @(
    @{
        name       = 'opportunities-archive'
        path       = '/'
        waitFor    = "tbody tr[data-symbol=$symbol]"
        storage    = @{ 'piq-trace' = 'workflow' }
        assertions = @(
            @{ type = 'count'; selector = '#show-archived'; atLeast = 1; description = 'the list offers a Show archived filter (DEC-146)' }
            @{ type = 'attribute'; selector = $archiveRow; name = 'data-archived'; equals = 'false'; description = 'the fixture is tracked before the action' }
            @{ type = 'count'; selector = "$archiveRow [data-action='archive']"; atLeast = 1; description = 'a tracked row offers Archive — the word is never Delete (DEC-146)' }
            @{ type = 'expression'; expression = 'Array.from(document.querySelectorAll("button")).filter(b => /^\s*delete\s*$/i.test(b.innerText)).length'; equals = 0; description = 'no control on the page says Delete' }
        )
        then = @{
            action     = "new Promise((resolve, reject) => { const sleep = (ms) => new Promise(r => setTimeout(r, ms)); const row = () => document.querySelector('$archiveRow'); (async () => { const archive = row() && row().querySelector('[data-action=archive]'); if (!archive) { throw new Error('the tracked row offers no Archive action'); } archive.click(); for (let i = 0; i < 100 && !document.querySelector('[data-action=confirm-archive]'); i++) { await sleep(50); } const confirm = document.querySelector('[data-action=confirm-archive]'); if (!confirm) { throw new Error('the archive confirmation did not appear'); } confirm.click(); for (let i = 0; i < 100 && row(); i++) { await sleep(50); } if (row()) { throw new Error('the archived ticker is still in the default list'); } const rail = document.querySelector('.piq-diagnostics-rail'); if (!rail) { throw new Error('the diagnostics rail is missing'); } rail.click(); for (let i = 0; i < 100 && !document.querySelector('.piq-diagnostics-group'); i++) { await sleep(50); } if (!document.querySelector('.piq-diagnostics-group')) { throw new Error('the archive calls were not grouped'); } const groupCopy = document.querySelector('.piq-diagnostics-group [data-action=copy-group]'); if (!groupCopy) { throw new Error('the group offers no Copy control'); } groupCopy.click(); for (let i = 0; i < 100 && !document.querySelector('.piq-diagnostics-copied'); i++) { await sleep(50); } if (!document.querySelector('.piq-diagnostics-copied')) { throw new Error('copying the group reported nothing'); } resolve(true); })().catch(reject); })"
            restore    = "new Promise((resolve, reject) => { const sleep = (ms) => new Promise(r => setTimeout(r, ms)); const row = () => document.querySelector('$archiveRow'); (async () => { const hide = document.querySelector('.piq-diagnostics-toggle'); if (hide && document.querySelector('.piq-diagnostics-list')) { hide.click(); } for (let i = 0; i < 100 && document.querySelector('.piq-diagnostics-list'); i++) { await sleep(50); } const filter = document.querySelector('#show-archived'); if (!filter) { throw new Error('the Show archived filter is missing'); } if (!filter.checked) { filter.click(); } for (let i = 0; i < 100 && (!row() || row().getAttribute('data-archived') !== 'true'); i++) { await sleep(50); } const archived = row(); if (!archived || archived.getAttribute('data-archived') !== 'true') { throw new Error('the archived ticker did not return under the filter'); } const restore = archived.querySelector('[data-action=restore]'); if (!restore) { throw new Error('the archived row offers no Restore action'); } restore.click(); for (let i = 0; i < 100 && !document.querySelector('[data-action=confirm-restore]'); i++) { await sleep(50); } const confirm = document.querySelector('[data-action=confirm-restore]'); if (!confirm) { throw new Error('the restore confirmation did not appear'); } confirm.click(); for (let i = 0; i < 100 && (!row() || row().getAttribute('data-archived') !== 'false'); i++) { await sleep(50); } const tracked = row(); if (!tracked || tracked.getAttribute('data-archived') !== 'false') { throw new Error('the ticker did not return to the tracked list'); } const box = document.querySelector('#show-archived'); if (box && box.checked) { throw new Error('the page left the archive filter on after a restore'); } const rail = document.querySelector('.piq-diagnostics-rail'); if (rail) { rail.click(); } for (let i = 0; i < 100 && !document.querySelector('.piq-diagnostics-group-label'); i++) { await sleep(50); } const label = document.querySelector('.piq-diagnostics-group-label'); if (!label || !label.innerText.startsWith('Restore $symbol')) { throw new Error('the restore was not grouped: ' + (label ? label.innerText : 'no group')); } resolve(true); })().catch(reject); })"
            assertions = @(
                @{ type = 'expression'; expression = "document.querySelectorAll('$archiveRow').length"; equals = 0; description = 'the archived ticker left the default list' }
                @{ type = 'text'; selector = '.piq-archive-note'; contains = 'is archived'; description = 'the page says what archiving did' }
                @{ type = 'expression'; expression = "document.querySelector('#show-archived').checked"; equals = $false; description = 'the ordinary read did not ask for archived rows' }
                @{ type = 'text'; selector = '.piq-diagnostics-group-label'; contains = "Archive $symbol"; description = 'the archive calls are one group named for the action (DEC-147)' }
                @{ type = 'text'; selector = '.piq-diagnostics-group-meta'; contains = 'call'; description = 'the group header counts the calls' }
                @{ type = 'text'; selector = '.piq-diagnostics-group .piq-diagnostics-request'; contains = 'GET /api/opportunities?skip=0&take=50'; description = 'the group carries the whole request line, method and query included (DEC-149)' }
                @{ type = 'expression'; expression = "(() => Array.from(document.querySelectorAll('.piq-diagnostics-group .piq-diagnostics-request')).some(r => r.innerText.includes('/archive')) ? 'has-archive-route' : 'no-archive-route')()"; equals = 'has-archive-route'; description = 'the group holds the archive POST' }
                @{ type = 'expression'; expression = "(() => Array.from(document.querySelectorAll('.piq-diagnostics-group .piq-diagnostics-message')).some(m => m.innerText.includes('/api/') || /^(GET|POST|PUT|DELETE|PATCH) /.test(m.innerText)) ? 'request-in-message' : 'request-separate')()"; equals = 'request-separate'; description = 'no message line carries the method or the URI (DEC-149)' }
                @{ type = 'expression'; expression = "(() => { const g = document.querySelector('.piq-diagnostics-group'); const m = g && g.querySelector('.piq-diagnostics-message'); const r = g && g.querySelector('.piq-diagnostics-request'); if (!m || !r) { return 'missing'; } const mr = m.getBoundingClientRect(); const rr = r.getBoundingClientRect(); return (rr.top >= mr.bottom - 1 ? 'below' : 'same-row') + '|' + getComputedStyle(r).gridColumnStart + '|' + getComputedStyle(r).gridColumnEnd + '|' + ((r.innerText.startsWith('GET ') || r.innerText.startsWith('POST ')) ? 'method' : 'no-method'); })()"; equals = 'below|1|-1|method'; description = 'the whole request line is its own row spanning the entry (DEC-149)' }
                @{ type = 'count'; selector = ".piq-diagnostics-group [data-action=copy-group]"; atLeast = 1; description = 'each group offers its own Copy (DEC-148)' }
                @{ type = 'expression'; expression = "(() => { const b = Array.from(document.querySelectorAll('.piq-diagnostics-actions button')).find(button => button.innerText.trim() === 'Copy all'); return b ? 'copy-all' : 'missing'; })()"; equals = 'copy-all'; description = 'the bar offers Copy all (DEC-148)' }
                @{ type = 'expression'; expression = "(() => { const el = document.querySelector('.piq-diagnostics-copied'); if (!el) { return 'silent'; } const t = el.innerText.trim(); return t === 'Copied Archive $symbol.' ? 'copied' : (/refused/.test(t) ? 'refused' : t); })()"; equals = 'copied'; description = 'copying a group names the action it copied (DEC-148)' }
            )
        }
    }
    @{
        name       = 'opportunities-restored'
        path       = '/'
        waitFor    = $archiveRow
        assertions = @(
            @{ type = 'attribute'; selector = $archiveRow; name = 'data-archived'; equals = 'false'; description = 'the restored ticker is in the default list again (DEC-146)' }
            @{ type = 'text'; selector = "$archiveRow .piq-archive-state"; contains = 'Tracked'; description = 'the row says it is tracked' }
            @{ type = 'count'; selector = "$archiveRow [data-action='archive']"; atLeast = 1; description = 'a restored row offers Archive again' }
            @{ type = 'expression'; expression = "document.querySelectorAll('$archiveRow [data-action=restore]').length"; equals = 0; description = 'a tracked row offers no Restore action' }
        )
    }
)
# WAVE-3.24 (DEC-150): the workbench authors the thesis for a principal holding Thesis.Modify, and names the capability it
# needs otherwise. One route, its assertions chosen by the identity the check signed in as.
# WAVE-3.27 (DEC-151): the detail page fills the ticker's record for a principal holding Opportunity.Update, and offers no
# action to one that does not.
$refreshAssertions = if ($canArchive) {
    @(
        @{ type = 'count'; selector = '[data-action=refresh-ticker]'; atLeast = 1; description = 'the detail page offers the refresh to a principal holding Opportunity.Update (DEC-151)' }
        @{ type = 'count'; selector = '[data-action=backfill-history]'; atLeast = 1; description = 'the detail page offers the history backfill to a principal holding Opportunity.Update (DEC-152)' }
        @{ type = 'count'; selector = '[data-action=refresh-filings]'; atLeast = 1; description = 'the detail page offers the filing re-capture to a principal holding Opportunity.Update (WI-0231)' }
        @{ type = 'count'; selector = '[data-action=fill-record]'; atLeast = 1; description = 'the detail page offers one action that fills whatever the record is missing (WI-0233)' }
        @{ type = 'count'; selector = '[data-action=fill-plan]'; atLeast = 1; description = 'the detail page shows what a fill would cost before the button is pressed (WI-0236)' }
        @{ type = 'count'; selector = '[data-action=artifacts-panel]'; atLeast = 1; description = 'the detail page lists the raw artifacts the catalog recorded (DEC-164)' }
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=purge-panel]').length"; equals = 0; description = 'a portfolio manager is offered archive, never purge (DEC-153)' }
    )
} else {
    @(
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=refresh-ticker]').length + document.querySelectorAll('[data-action=backfill-history]').length"; equals = 0; description = 'an account without Opportunity.Update is offered no refresh or backfill action' }
    )
}

$routes += @(
    @{
        name       = 'detail-refresh'
        path       = "/opportunities/$opportunityId"
        waitFor    = 'h1'
        assertions = @($refreshAssertions)
    }
)
# WAVE-3.46 (WI-0227): a panel whose table is wider than the panel takes the panel's full width and wraps, while a compact table keeps its
# look. The screening workbench carries the longest table, so it is where the rule is proved.
$routes += @(
    @{
        name       = 'screening-wide-table'
        path       = '/workbench/screening'
        waitFor    = '.piq-table'
        assertions = @(
            @{ type = 'expression'; expression = "document.querySelector('section.piq-long-table') ? 'marked' : 'unmarked'"; equals = 'marked'; description = 'the table that overflows its panel is marked as long (WI-0227)' }
            @{ type = 'expression'; expression = "(() => { const s = document.querySelector('section.piq-long-table'); const w = s.querySelector('.piq-table-wrap'); const t = s.querySelector('.piq-table'); const fits = t.clientWidth <= w.clientWidth + 2; const fullWidth = s.getBoundingClientRect().width >= s.parentElement.getBoundingClientRect().width - 1; return (fits && fullWidth) ? 'full-width' : ('fits=' + fits + ',full=' + fullWidth + ',table=' + t.clientWidth + ',wrap=' + w.clientWidth + ',panel=' + Math.round(s.getBoundingClientRect().width) + ',parent=' + Math.round(s.parentElement.getBoundingClientRect().width)); })()"; equals = 'full-width'; description = 'the long table uses the panel full width and wraps instead of standing fixed (WI-0227)' }
            @{ type = 'expression'; expression = "(() => { const c = document.querySelector('.piq-content'); return (c && c.classList.contains('piq-content-wide') && getComputedStyle(c).maxWidth === 'none') ? 'unbounded' : ('class=' + (c ? c.classList.contains('piq-content-wide') : 'none') + ',max-width=' + (c ? getComputedStyle(c).maxWidth : 'none')); })()"; equals = 'unbounded'; description = 'a page with a long table may use the whole main column, not the reading measure (WI-0229)' }
            @{ type = 'expression'; expression = "(() => { const t = document.querySelector('.piq-table'); const gaps = []; let e = t.closest('.piq-table-wrap'); while (e && !e.matches('.piq-content, main')) { if (e.matches('.piq-panel, .piq-zone, .piq-zone-wide')) { gaps.push((e.className.split(' ')[0]) + ':' + Math.round(e.parentElement.getBoundingClientRect().width - e.getBoundingClientRect().width)); } e = e.parentElement; } return gaps.length > 0 && gaps.every((gap) => gap.endsWith(':0') || gap.endsWith(':1')) ? 'stretched' : ('gaps=' + gaps.join(',')); })()"; equals = 'stretched'; description = 'every panel between the table and the page is stretched to its parent width (WI-0228)' }
            @{ type = 'expression'; expression = "(() => { const b = document.querySelector('.piq-table td [data-action=read-live-scorecard]'); if (!b) { return 'missing'; } const icon = b.querySelector('svg.piq-icon'); const text = (b.innerText || '').trim(); return (icon && text.length === 0 && (b.getAttribute('aria-label') || '').startsWith('Read the live scorecard')) ? 'icon-only' : ('icon=' + !!icon + ',text=' + text.length); })()"; equals = 'icon-only'; description = 'the scorecard column is an icon with an accessible name, not a sentence (WAVE-6.6, WI-0333)' }
        )
    }
)
# WAVE-3.45 (WI-0226): the regression the lead found — a collapsed panel must keep its control, or it can never be opened again. The route
# collapses the first section, checks the toggle is still visible, clicks it again, and checks the body is back.
$routes += @(
    @{
        name       = 'dashboard-reopen'
        path       = '/'
        waitFor    = '.piq-collapse-toggle'
        assertions = @(
            @{ type = 'expression'; expression = "document.querySelectorAll('.piq-collapse-toggle').length > 0 ? 'ready' : 'missing'"; equals = 'ready'; description = 'the collapse control is present (WI-0226)' }
        )
        then       = @{
            action     = "(() => { document.querySelectorAll('section.piq-zone, section.piq-panel').forEach((s) => s.setAttribute('data-piq-collapsed', 'false')); const t = document.querySelector('.piq-collapse-toggle'); const s = t.closest('section'); t.click(); const collapsed = s.getAttribute('data-piq-collapsed') === 'true'; const toggleVisible = getComputedStyle(t).display !== 'none'; t.click(); const reopened = s.getAttribute('data-piq-collapsed') === 'false'; const body = Array.from(s.children).find((c) => !c.classList.contains('piq-zone-header') && !c.classList.contains('piq-collapse-toggle') && c.tagName !== 'H2'); const bodyVisible = body ? getComputedStyle(body).display !== 'none' : true; document.body.dataset.piqReopenCheck = (collapsed && toggleVisible && reopened && bodyVisible) ? 'reopenable' : ('collapsed=' + collapsed + ',toggleVisible=' + toggleVisible + ',reopened=' + reopened + ',bodyVisible=' + bodyVisible); return true; })()"
            assertions = @(
                @{ type = 'expression'; expression = "document.body.dataset.piqReopenCheck"; equals = 'reopenable'; description = 'a collapsed panel keeps its control and opens again (WI-0226)' }
            )
        }
    }
)
# WAVE-3.41 (DEC-165): the administrator catalog. Only an administration principal sees the list; a reader is told why it is not theirs.
$canPurge = @($issued.capabilities) -contains 'Administration.Manage'
$catalogAssertions = if ($canPurge) {
    @(
        @{ type = 'count'; selector = '[data-action=catalog-admin]'; atLeast = 1; description = 'the catalog page lists what the platform holds, for an administrator (DEC-165)' }
        @{ type = 'count'; selector = '[data-action=catalog-delete]'; atLeast = 1; description = 'an administrator can delete one artifact from the row' }
        @{ type = 'expression'; expression = "(() => { const th = document.querySelector('.piq-table th'); if (!th) return 'no-th'; const s = getComputedStyle(th); return (s.textTransform === 'uppercase' && s.letterSpacing !== 'normal' && s.backgroundColor !== 'rgba(0, 0, 0, 0)') ? 'styled' : 'tt=' + s.textTransform + ',ls=' + s.letterSpacing + ',bg=' + s.backgroundColor; })()"; equals = 'styled'; description = 'the tabulated data keeps its header styling (WI-0223)' }
        @{ type = 'expression'; expression = "(() => { const t = document.querySelector('.piq-table'); const s = getComputedStyle(t); const td = t.querySelector('td'); const p = getComputedStyle(td); return (s.borderCollapse === 'collapse' && p.paddingTop !== '0px') ? 'styled' : 'bc=' + s.borderCollapse + ',pt=' + p.paddingTop; })()"; equals = 'styled'; description = 'the tabulated data keeps its cell padding and collapsed borders (WI-0223)' }
    )
} else {
    @(
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=catalog-admin]').length"; equals = 0; description = 'a reader is not offered the catalog (DEC-165)' }
    )
}

$routes += @(
    @{
        name       = 'catalog'
        path       = '/catalog'
        waitFor    = if ($canPurge) { '[data-action=catalog-delete]' } else { '.piq-callout' }
        assertions = @($catalogAssertions)
    }
)
# WAVE-3.39 (DEC-163): every zone and panel collapses. The dashboard carries the most of them, so it is where the behaviour is proved:
# open by default, collapsed by the toggle, and the toggle reports the state.
$routes += @(
    @{
        name       = 'dashboard-collapse'
        path       = '/'
        waitFor    = '.piq-collapse-toggle'
        assertions = @(
            @{ type = 'expression'; expression = "document.querySelectorAll('[data-piq-collapsed=true]').length"; equals = 0; description = 'every zone starts open (DEC-163)' }
        @{ type = 'expression'; expression = "(() => { const text = document.body.innerText; return text.includes('Classified Unclassified') ? 'placeholder' : 'readable'; })()"; equals = 'readable'; description = 'no timeline entry prints a placeholder classification (WI-0230)' }
            @{ type = 'expression'; expression = "(() => { const t = document.querySelector('.piq-collapse-toggle'); const s = t.closest('section'); const tr = t.getBoundingClientRect(); const sr = s.getBoundingClientRect(); const h = s.querySelector('h2').getBoundingClientRect(); const dx = sr.right - tr.right; const dy = Math.abs(tr.top - h.top); return (dx >= 0 && dx < 28 && dy < 28) ? 'placed' : 'right=' + Math.round(dx) + ',dy=' + Math.round(dy); })()"; equals = 'placed'; description = 'the toggle is an icon at the far right of the panel title line (WI-0222)' }
        )
        then       = @{
            action     = "(() => { document.querySelectorAll('section.piq-zone, section.piq-panel').forEach((s) => s.setAttribute('data-piq-collapsed', 'false')); document.querySelector('.piq-collapse-toggle').click(); return true; })()"
            assertions = @(
                @{ type = 'expression'; expression = "document.querySelectorAll('[data-piq-collapsed=true]').length > 0 ? 'collapsed' : 'open'"; equals = 'collapsed'; description = 'a zone collapses when its toggle is used' }
                @{ type = 'attribute'; selector = '.piq-collapse-toggle'; name = 'aria-expanded'; equals = 'false'; description = 'the toggle reports the collapsed state to assistive technology' }
                @{ type = 'expression'; expression = "(() => { const t = document.querySelector('.piq-collapse-toggle'); const s = t.closest('section'); const body = Array.from(s.children).find((c) => !c.classList.contains('piq-zone-header') && !c.classList.contains('piq-collapse-toggle') && c.tagName !== 'H2'); return (s.getAttribute('data-piq-collapsed') === 'true' && body && getComputedStyle(body).display === 'none') ? 'collapsed' : ('state=' + s.getAttribute('data-piq-collapsed') + ',body=' + (body ? getComputedStyle(body).display : 'none')); })()"; equals = 'collapsed'; description = 'the collapsed panel actually hides its body (WI-0222)' }
            )
        }
    }
)
# WAVE-3.39 (WI-0218): the erasure act is an icon that expands. Only an administration principal sees it, so the route exists only
# for that identity: collapsed by default, expanded by the icon, and the destructive action lives inside the expanded panel.
$canPurge = @($issued.capabilities) -contains 'Administration.Manage'

if ($canPurge) {
    $routes += @{
        name       = 'detail-purge'
        path       = "/opportunities/$opportunityId"
        waitFor    = '[data-action=purge-toggle]'
        assertions = @(
            @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=purge-panel]').length"; equals = 0; description = 'the purge panel stays collapsed until the icon is used (WI-0218)' }
        )
        then       = @{
            action     = "(() => { document.querySelector('[data-action=purge-toggle]').click(); return true; })()"
            assertions = @(
                @{ type = 'count'; selector = '[data-action=purge-panel]'; atLeast = 1; description = 'the icon expands the purge panel' }
                @{ type = 'count'; selector = '[data-action=purge-ticker]'; atLeast = 1; description = 'the expanded panel carries the destructive action' }
            )
        }
    }
}
$thesisAssertions = if ($canAuthorThesis) {
    @(
        @{ type = 'count'; selector = '[data-role=thesis-editor]'; atLeast = 1; description = 'the workbench offers the thesis editor to a principal holding Thesis.Modify (DEC-150)' }
        @{ type = 'count'; selector = '#thesis-statement'; atLeast = 1; description = 'the statement field is present' }
        @{ type = 'count'; selector = '[data-action=save-thesis]'; atLeast = 1; description = 'the editor offers Save' }
        @{ type = 'count'; selector = '[data-role=thesis-transition]'; atLeast = 1; description = 'the workbench offers the lifecycle control (DEC-150)' }
        @{ type = 'count'; selector = '#thesis-transition-reason'; atLeast = 1; description = 'the move requires a reason' }
        @{ type = 'count'; selector = '[data-action=transition-thesis]'; atLeast = 1; description = 'the move is one control' }
        @{ type = 'count'; selector = '[data-role=thesis-evidence]'; atLeast = 1; description = 'the workbench offers the assumption evidence control (DEC-150)' }
        @{ type = 'count'; selector = '[data-action=record-evidence]'; atLeast = 1; description = 'evidence is recorded per assumption' }
        @{ type = 'count'; selector = '[data-role=thesis-expectation]'; atLeast = 1; description = 'the workbench offers the expectation form (DEC-150)' }
        @{ type = 'count'; selector = '#expectation-value'; atLeast = 1; description = 'the expectation form takes a value' }
        @{ type = 'count'; selector = '[data-action=submit-expectation]'; atLeast = 1; description = 'the expectation is one control' }
    )
} else {
    @(
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-role=thesis-editor], [data-action=save-thesis]').length"; equals = 0; description = 'an account without Thesis.Modify is offered no thesis editor (DEC-150)' }
        @{ type = 'text'; selector = '.piq-thesis-readonly'; contains = 'Thesis.Modify'; description = 'the page names the capability authoring needs' }
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=transition-thesis], #thesis-transition-reason').length"; equals = 0; description = 'an account without Thesis.Modify is offered no lifecycle control (DEC-150)' }
        @{ type = 'text'; selector = '.piq-thesis-transition-readonly'; contains = 'Thesis.Modify'; description = 'the page names the capability the move needs' }
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=record-evidence], [data-action=submit-expectation], [data-action=record-outcome]').length"; equals = 0; description = 'an account without Thesis.Modify is offered no evidence or expectation control (DEC-150)' }
        @{ type = 'text'; selector = '.piq-thesis-expectation-readonly'; contains = 'Thesis.Modify'; description = 'the page names the capability the expectation needs' }
    )
}

$routes += @(
    @{
        name       = 'workbench-thesis'
        path       = "/workbench/thesis/$opportunityId"
        waitFor    = 'h1'
        assertions = $thesisAssertions
    }
)

# WAVE-4.7 (WI-0252, WI-0290): the valuation surface. The workbench panel is proved against the recorded assessment, the grid
# derived beside it and the recorded plan; the detail block is proved against the same read. An author sees the gated form; a
# reader sees the table and the capability the form needs (WI-0200's precedent).
$valuationAssertions = if ($canAuthorThesis) {
    @(
        @{ type = 'count'; selector = '[data-role=valuation]'; atLeast = 1; description = 'the valuation panel renders on the workbench (WI-0252)' }
        @{ type = 'text'; selector = '[data-role=valuation-disclosure]'; contains = 'recommends nothing'; description = 'the disclosure travels to the panel (DEC-185)' }
        @{ type = 'count'; selector = '[data-role=valuation-table] tbody tr[data-scenario]'; atLeast = 3; description = 'the method × scenario table draws one row per authored scenario' }
        @{ type = 'count'; selector = '[data-role=valuation-margin]'; atLeast = 1; description = 'the margin arithmetic draws' }
        @{ type = 'count'; selector = '[data-role=valuation-distance]'; atLeast = 1; description = 'the distance from the last close travels beside the maximum price' }
        @{ type = 'count'; selector = '[data-role=valuation-strip] svg'; atLeast = 1; description = 'the range strip is a hand-written SVG, not a package (DEC-063)' }
        @{ type = 'count'; selector = '[data-role=valuation-sensitivity] [data-cell]'; atLeast = 9; atMost = 9; description = 'the sensitivity grid draws its nine cells (WI-0290)' }
        @{ type = 'count'; selector = '[data-role=valuation-sensitivity] [data-cell][data-base=true]'; atLeast = 1; atMost = 1; description = 'exactly one cell is the base cell' }
        @{ type = 'count'; selector = '[data-role=valuation-ladder] tbody tr[data-tranche]'; atLeast = 3; description = 'the tranche ladder draws the recorded rungs' }
        @{ type = 'text'; selector = '[data-role=valuation-not-an-order]'; contains = 'no order'; description = 'the plan states in its own field that it is not an order (DEC-185)' }
        @{ type = 'count'; selector = '[data-role=valuation-provenance] li[data-input]'; atLeast = 5; description = 'the provenance footer names the inputs and their dates' }
        @{ type = 'count'; selector = '[data-role=valuation-form]'; atLeast = 1; description = 'the assumption form is offered to an account holding Thesis.Modify' }
        @{ type = 'count'; selector = '[data-role=valuation-comparison]'; atLeast = 1; description = 'the comparison of two recorded assessments renders (WI-0254)' }
        @{ type = 'count'; selector = '[data-role=valuation-comparison-summary]'; atLeast = 1; description = 'the comparison says in a sentence what changed, or that nothing did' }
        @{ type = 'count'; selector = '[data-role=valuation-external]'; atLeast = 1; description = 'the external figure is quoted beside the arithmetic (WI-0255)' }
        @{ type = 'text'; selector = '[data-role=valuation-external-label]'; contains = 'External:'; description = 'the external figure is labelled as somebody else''s number' }
    )
} else {
    @(
        @{ type = 'count'; selector = '[data-role=valuation]'; atLeast = 1; description = 'the valuation panel renders for a reader (WI-0252)' }
        @{ type = 'text'; selector = '[data-role=valuation-disclosure]'; contains = 'recommends nothing'; description = 'the disclosure reaches a reader too (DEC-185)' }
        @{ type = 'expression'; expression = "document.querySelectorAll('[data-role=valuation-form], [data-action=save-valuation-assumptions]').length"; equals = 0; description = 'an account without Thesis.Modify is offered no assumption form' }
        @{ type = 'text'; selector = '.piq-valuation-readonly'; contains = 'Thesis.Modify'; description = 'the page names the capability the form needs (WI-0200)' }
        @{ type = 'count'; selector = '[data-role=valuation-comparison]'; atLeast = 1; description = 'a reader sees what changed since the previous assessment (WI-0254)' }
        @{ type = 'count'; selector = '[data-role=valuation-comparison-summary]'; atLeast = 1; description = 'the comparison says in a sentence what changed, or that nothing did' }
        @{ type = 'count'; selector = '[data-role=valuation-external]'; atLeast = 1; description = 'the external figure is quoted beside the arithmetic (WI-0255)' }
        @{ type = 'text'; selector = '[data-role=valuation-external-label]'; contains = 'External:'; description = 'the external figure is labelled as somebody else''s number' }
    )
}

$routes += @(
    @{
        name       = 'workbench-valuation'
        path       = "/workbench/thesis/$opportunityId"
        waitFor    = '[data-role=valuation]'
        assertions = $valuationAssertions
    }
    @{
        name       = 'detail-valuation'
        path       = "/opportunities/$opportunityId"
        waitFor    = '[data-role=valuation-detail]'
        assertions = @(
            @{ type = 'count'; selector = '[data-role=valuation-detail]'; atLeast = 1; description = 'the detail page carries the compact valuation block (WI-0252)' }
            @{ type = 'count'; selector = '[data-role=valuation-detail] .piq-fact'; atLeast = 3; description = 'the block names the base composite, the maximum price and the last close' }
            @{ type = 'count'; selector = '[data-role=valuation-detail] a.piq-button'; atLeast = 1; description = 'the block links to the workbench' }
        )
    }
)

# WAVE-4.11 (WI-0263): the valuation board — one row per tracked ticker, a range strip per row, the technical context and the
# recorded tiers. It reads; it writes nothing, so one route serves both identities.
$routes += @(
    @{
        name       = 'valuation-board'
        path       = '/valuation'
        waitFor    = '[data-role=board-table]'
        assertions = @(
            @{ type = 'count'; selector = '[data-role=board-table] tbody tr[data-symbol]'; atLeast = 1; description = 'the board draws one row per tracked ticker (WI-0263)' }
            @{ type = 'text'; selector = '[data-role=board-note]'; contains = 'recommends nothing'; description = 'the board carries the disclosure' }
            @{ type = 'count'; selector = '[data-role=board-table] th'; atLeast = 17; description = 'the workbook columns and the technical-context column are the table header' }
            @{ type = 'count'; selector = 'svg[data-role=board-strip]'; atLeast = 1; description = 'a range strip is drawn per row, hand-written over the tokens' }
            @{ type = 'count'; selector = '[data-role=board-table] tr[data-context]'; atLeast = 0; atMost = 0; description = 'no second line is drawn under a row (WAVE-6.16, WI-0343)' }
            @{ type = 'expression'; expression = "(() => { const rows = document.querySelectorAll('[data-role=board-table] tbody tr[data-symbol]'); const icons = document.querySelectorAll('[data-role=board-table] [data-role=board-technical]'); if (!rows.length || icons.length !== rows.length) { return 'rows=' + rows.length + ',icons=' + icons.length; } const t = icons[0].getAttribute('title') || ''; const label = icons[0].getAttribute('aria-label') || ''; const text = (icons[0].innerText || '').trim(); const p = t.match(/50-session distance (-?\d+\.\d{2})%/); const q = t.match(/200-session distance (-?\d+\.\d{2})%/); const r = t.match(/14-session index (\d+\.\d)\b/); if (!p || !q || !r) { return 'line=' + t.slice(0, 160); } const sane = Math.abs(parseFloat(p[1])) <= 100 && Math.abs(parseFloat(q[1])) <= 100; return (sane && label === t && text.length === 0) ? 'icon-only' : ('sane=' + sane + ',label=' + (label === t) + ',text=' + text.length); })()"; equals = 'icon-only'; description = 'each row ends with a technical-context icon whose tooltip is formatted and whose accessible name is the same sentence (WAVE-6.16, WI-0343)' }
            @{ type = 'count'; selector = '[data-action=run-valuation-pass]'; atLeast = 1; description = 'the board offers the valuation pass as one control (WAVE-6.8)' }
            @{ type = 'expression'; expression = "(() => { const row = document.querySelector('[data-role=valuation-pass]'); if (!row) { return 'missing'; } const field = row.querySelector('.piq-field'); const button = row.querySelector('[data-action=run-valuation-pass]'); if (!field || !button) { return 'missing parts'; } const control = field.querySelector('select, input'); if (!control) { return 'no control'; } const cb = control.getBoundingClientRect(); const bb = button.getBoundingClientRect(); const bottom = Math.abs(cb.bottom - bb.bottom); const height = Math.abs(cb.height - bb.height); return (bottom <= 1.5 && height <= 1.5) ? 'aligned' : ('bottom=' + bottom.toFixed(1) + ',height=' + height.toFixed(1)); })()"; equals = 'aligned'; description = 'the Run button sits on the same row as the scope control, bottom-aligned and the same height (WAVE-6.17, WI-0344)' }
            @{ type = 'count'; selector = '[data-role=valuation-form-scope]'; atLeast = 0; atMost = 1; description = 'the valuation form says what it saves (WAVE-6.12)' }
            @{ type = 'count'; selector = '#valuation-pass-group option'; atLeast = 1; description = 'the pass scope is a picker with at least the all-tracked option (WAVE-6.8)' }
            @{ type = 'expression'; expression = "(() => { const a = document.querySelector('[data-role=board-ticker]'); if (!a) { return 'missing'; } const text = (a.innerText || '').trim(); const title = (a.getAttribute('title') || '').trim(); const cell = a.closest('th'); const name = cell ? cell.querySelector('.piq-muted') : null; return (text.length > 0 && text.indexOf(' ') === -1 && title.length > 0 && !name) ? 'ticker-only' : ('text=' + text + ',title=' + (title || 'none') + ',name=' + !!name); })()"; equals = 'ticker-only'; description = 'the ticker is the cell and its company name is the hover, not a second line (WAVE-6.7, WI-0334)' }
            @{ type = 'count'; selector = '[data-role=board-tiers] li[data-tiers]'; atLeast = 1; description = 'the recorded tiers are listed' }
        )
    }
)

# WAVE-4.18 (WI-0286, DEC-182): the group editor is two tabs around one working group. The route drives it the way a reader
# does — open it, reuse (or create) the one group named `Render fixture`, pick a ticker from the left pane, save, remove it
# and save again — and each step writes its verdict onto the dialog, so a step that silently did nothing fails the gate.
# The group is REUSED, never created per run: an earlier version left a `Render <timestamp>` group behind on every run with no
# way to delete it (there is no delete route), which is exactly the "repeated groups" the lead saw.
$groupEditorAction = @"
(async () => {
  const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
  const waitFor = async (probe, limit = 15000) => { const start = Date.now(); while (Date.now() - start < limit) { const value = probe(); if (value) { return value; } await sleep(50); } return null; };
  const dialog = () => document.querySelector('[data-action=ticker-groups-dialog]');
  const mark = (value) => { const element = dialog(); if (element) { element.setAttribute('data-verdict', value); } return value; };
  const symbol = '$symbol';
  const name = 'Render fixture';

  document.querySelector('[data-action=ticker-groups]').click();
  if (!await waitFor(() => document.querySelector('[data-action=groups-tab-members]'))) { return mark('no-tabs'); }
  if (!await waitFor(() => document.querySelector('[data-action=groups-list]'))) { return mark('no-list'); }

  const existing = Array.from(document.querySelectorAll('[data-action=groups-list] [data-group]')).find((button) => button.getAttribute('data-group') === name);

  if (existing) {
    existing.click();
    await sleep(150);
    const next = document.querySelector('[data-action=groups-open-members]');
    if (!next) { return mark('no-next'); }
    next.click();
  } else {
    const field = document.querySelector('[data-action=new-group-name]');
    const create = document.querySelector('[data-action=create-ticker-group]');
    if (!field || !create) { return mark('no-create'); }
    field.value = name;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    field.dispatchEvent(new Event('change', { bubbles: true }));
    await sleep(200);
    if (create.disabled) { return mark('create-disabled'); }
    create.click();
  }

  const search = await waitFor(() => document.querySelector('[data-action=group-member-search]'));
  if (!search) { return mark('no-picker'); }

  // The group is reused between runs, so anything a previous run left in it is removed and saved first: the route must not
  // depend on what the store happened to hold.
  const leftovers = Array.from(document.querySelectorAll('[data-action=group-members] [data-action=group-member-remove]'));
  if (leftovers.length > 0) {
    leftovers.forEach((button) => button.click());
    await sleep(250);
    const reset = document.querySelector('[data-action=groups-save]');
    if (!reset || reset.disabled) { return mark('reset-disabled'); }
    reset.click();
    if (!await waitFor(() => document.querySelector('[data-action=groups-save]').disabled)) { return mark('reset-failed'); }
  }

  search.value = symbol;
  search.dispatchEvent(new Event('input', { bubbles: true }));

  const option = await waitFor(() => document.querySelector('[data-action=group-member-results] li[data-symbol="' + symbol + '"] input[type=checkbox]'));
  if (!option) { return mark('no-match'); }
  option.click();

  if (!await waitFor(() => document.querySelector('[data-action=group-members] li[data-member="' + symbol + '"]'))) { return mark('not-picked'); }

  const save = document.querySelector('[data-action=groups-save]');
  if (!save || save.disabled) { return mark('save-disabled'); }
  save.click();

  if (!await waitFor(() => document.querySelector('[data-action=group-members] li[data-member="' + symbol + '"]') && document.querySelector('[data-action=groups-save]').disabled)) { return mark('not-saved'); }

  const remove = document.querySelector('[data-action=group-members] li[data-member="' + symbol + '"] [data-action=group-member-remove]');
  if (!remove) { return mark('no-remove'); }
  remove.click();

  const second = document.querySelector('[data-action=groups-save]');
  if (!second || second.disabled) { return mark('second-save-disabled'); }
  second.click();

  if (!await waitFor(() => document.querySelector('[data-action=group-members] li[data-member="' + symbol + '"]') === null && document.querySelector('[data-action=groups-save]').disabled)) { return mark('not-cleared'); }

  return mark('reused-and-rebalanced');
})()
"@

$groupEditorRoutes = @(
    @{
        name       = 'opportunities-groups'
        path       = '/'
        waitFor    = 'tbody tr'
        assertions = @(
            @{ type = 'count'; selector = '[data-action=ticker-groups]'; atLeast = 1; description = 'the group editor opens from one icon (WI-0273)' }
        )
        then = @{
            action     = $groupEditorAction
            restore    = "document.querySelector('[data-action=ticker-groups-close]').click(); true"
            assertions = @(
                @{ type = 'attribute'; selector = '[data-action=ticker-groups-dialog]'; name = 'data-verdict'; equals = 'reused-and-rebalanced'; description = 'a ticker is picked from the left pane, saved, removed from the right pane and saved again (WI-0286)' }
                @{ type = 'expression'; expression = "(() => { const dialog = document.querySelector('[data-action=ticker-groups-dialog]'); return dialog && dialog.classList.contains('piq-modal-wide') ? 'wide' : 'narrow'; })()"; equals = 'wide'; description = 'the editor is the wide modal, not the narrow one it inherited (DEC-182)' }
                @{ type = 'count'; selector = '[role=tab][data-action=groups-tab-list], [role=tab][data-action=groups-tab-members]'; atLeast = 2; atMost = 2; description = 'the editor is exactly two tabs (DEC-182)' }
                @{ type = 'expression'; expression = "(() => { const tabs = Array.from(document.querySelectorAll('[role=tab]')); const selected = tabs.filter((tab) => tab.getAttribute('aria-selected') === 'true'); return tabs.length + '|' + selected.length + '|' + (selected[0] ? selected[0].getAttribute('data-action') : 'none'); })()"; equals = '2|1|groups-tab-members'; description = 'one tab is selected and it is the Members tab the action ended on' }
                @{ type = 'count'; selector = '[data-action=groups-panel-members]'; atLeast = 1; description = 'the Members panel is the one rendered' }
                @{ type = 'count'; selector = '.piq-groups-pane'; atLeast = 2; atMost = 2; description = 'the Members panel is two panes: the picker and the group (DEC-182)' }
                @{ type = 'count'; selector = '[data-action=groups-save]'; atLeast = 1; atMost = 1; description = 'membership is written by one Save action, not by every tick' }
                @{ type = 'expression'; expression = "(() => { const save = document.querySelector('[data-action=groups-save]'); return save ? save.disabled : 'missing'; })()"; equals = $true; description = 'after the round trip nothing is pending, so Save is disabled (DEC-182)' }
                @{ type = 'text'; selector = '[data-action=groups-save-state]'; contains = 'matches the record'; description = 'the footer says the membership matches the record' }
                @{ type = 'expression'; expression = "(() => { const field = document.querySelector('[data-action=group-member-search]'); const button = document.querySelector('[data-action=groups-save]'); if (!field || !button) { return 'missing'; } const style = getComputedStyle(field); const bare = style.borderTopStyle === 'none' || style.borderRadius === '0px' || style.paddingLeft === '0px' || style.minHeight === 'auto'; const sameAsButton = Math.abs(field.getBoundingClientRect().height - button.getBoundingClientRect().height) <= 4; return (bare ? 'bare' : 'styled') + '|' + (sameAsButton ? 'same-height' : 'height=' + Math.round(field.getBoundingClientRect().height) + '/' + Math.round(button.getBoundingClientRect().height)) + '|' + style.borderRadius; })()"; equals = 'styled|same-height|8px'; description = 'the search field carries the platform control style and the same height as the button beside it (WI-0287)' }
                @{ type = 'expression'; expression = "document.querySelectorAll('[data-action=group-members] li').length"; equals = 0; description = 'the fixture left the group, which the reused group needs to stay empty between runs' }
            )
        }
    }
)

$groupReadOnlyRoutes = @(
    @{
        name       = 'opportunities-groups-read-only'
        path       = '/'
        waitFor    = 'tbody tr'
        assertions = @(
            @{ type = 'count'; selector = '[data-action=ticker-groups]'; atLeast = 1; description = 'the editor is reachable for a reader who may only read groups' }
        )
        then = @{
            action     = "new Promise((resolve) => { document.querySelector('[data-action=ticker-groups]').click(); const timer = setInterval(() => { const tab = document.querySelector('[data-action=groups-tab-members]'); if (tab) { clearInterval(timer); tab.click(); setTimeout(() => resolve(true), 300); } }, 50); })"
            restore    = "document.querySelector('[data-action=ticker-groups-close]').click(); true"
            assertions = @(
                @{ type = 'count'; selector = '[data-action=group-member-search]'; atLeast = 0; atMost = 0; description = 'an account without Opportunity.Update is offered no membership picker (WI-0200 precedent)' }
                @{ type = 'expression'; expression = "(() => { const save = document.querySelector('[data-action=groups-save]'); return save ? 'offered' : 'absent'; })()"; equals = 'absent'; description = 'and no Save action, because there is nothing it could save' }
                @{ type = 'text'; selector = '[data-action=groups-panel-members]'; contains = 'Opportunity.Update'; description = 'the panel names the capability membership needs' }
            )
        }
    }
)

if ($canArchive) {
    $routes += $archiveRoutes
    $routes += $groupEditorRoutes
} else {
    Write-Host "  archive   the '$Identity' identity holds no Opportunity.Update; the two archive routes are skipped." -ForegroundColor DarkYellow
    $routes += $groupReadOnlyRoutes

    # WAVE-3.21 refinement: a principal without the capability must not be offered the action at all — the defect the lead
    # hit was an analyst's click being refused while the row stayed, which reads as "archiving is broken".
    $routes += @(
        @{
            name       = 'opportunities-read-only'
            path       = '/'
            waitFor    = "tbody tr[data-symbol=$symbol]"
            assertions = @(
                @{ type = 'expression'; expression = "document.querySelectorAll('$archiveRow [data-action=archive], $archiveRow [data-action=restore]').length"; equals = 0; description = 'an account without Opportunity.Update is offered no Archive or Restore action (WAVE-3.21 refinement)' }
                @{ type = 'text'; selector = '.piq-archive-readonly'; contains = 'Opportunity.Update'; description = 'the page names the capability the action needs' }
            )
        }
    )
}

$job = [ordered]@{
    session = $session
    theme   = $Theme
    routes  = $routes
}

$outDir = Join-Path $RepoRoot "artifacts/render-check/$Theme"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$jobPath = Join-Path $outDir 'job.json'
$job | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $jobPath -Encoding utf8

$driver = Join-Path $RepoRoot 'tools/client-render-check/check.mjs'

Write-Host ""
Write-Host "Client render check — $BaseUrl ($Theme)" -ForegroundColor Cyan
Write-Host "  browser  $browser"

$output = & node $driver --browser $browser --base-url $BaseUrl --job $jobPath --out $outDir --timeout ($TimeoutSeconds * 1000) 2>&1
$exit = $LASTEXITCODE

$line = $output | Where-Object { $_ -like 'RESULT_JSON *' } | Select-Object -Last 1
if (-not $line) {
    $output | ForEach-Object { Write-Host $_ }
    Write-Host "FAIL  the driver produced no result (exit $exit)." -ForegroundColor Red
    exit 1
}

$result = ($line.Substring('RESULT_JSON '.Length)) | ConvertFrom-Json

# The numbers are the evidence; the JSON is kept beside the PNGs so a reviewer can read exactly what was asserted.
$line.Substring('RESULT_JSON '.Length) | Set-Content -LiteralPath (Join-Path $outDir 'result.json') -Encoding utf8

Write-Host "  product  $($result.browser)"
Write-Host ""

foreach ($route in $result.routes) {
    if ($null -ne $route.dump) {
        Write-Host ("  {0}: apexcharts={1} plotly={2}" -f $route.name, $route.dump.apexCharts, $route.dump.plotlyCharts) -ForegroundColor DarkGray
    }
}

$rows = foreach ($route in $result.routes) {
    if ($route.failure) {
        [pscustomobject]@{ Route = $route.name; Assertion = 'route'; Ok = $false; Detail = $route.failure }
    }

    foreach ($assertion in $route.assertions) {
        [pscustomobject]@{
            Route     = $route.name
            Assertion = $assertion.description
            Ok        = $assertion.ok
            Detail    = $assertion.actual
        }
    }

    foreach ($assertion in $route.thenAssertions) {
        [pscustomobject]@{
            Route     = $route.name
            Assertion = $assertion.description
            Ok        = $assertion.ok
            Detail    = $assertion.actual
        }
    }

    foreach ($exception in $route.exceptions) {
        [pscustomobject]@{ Route = $route.name; Assertion = 'uncaught exception'; Ok = $false; Detail = $exception }
    }
}

$rows | Format-Table -AutoSize -Wrap Route, Assertion, Ok, Detail

# WAVE-3.21 (DEC-146): whatever the routes did, the fixture leaves this run tracked — the chart routes need its bars.
Restore-RenderFixture

$failed = @($result.routes | Where-Object { -not $_.ok })

if ($failed.Count -gt 0) {
    Write-Host ("FAILED: {0} of {1} routes did not render as asserted." -f $failed.Count, @($result.routes).Count) -ForegroundColor Red
    foreach ($route in $failed) {
        Write-Host ("  {0}  {1}  {2}" -f $route.name, $route.path, $route.screenshot) -ForegroundColor DarkYellow
    }
    exit 1
}

Write-Host ("PASS — {0} routes rendered, {1} assertions held. The PNGs are in $outDir (git-ignored)." -f `
    @($result.routes).Count, @($rows).Count) -ForegroundColor Green
exit 0





