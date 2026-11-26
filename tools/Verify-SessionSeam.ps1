#requires -Version 7.0
<#
.SYNOPSIS
    Verifies the session seam: the invariants that must hold for one wave to close and the next to open.

.DESCRIPTION
    AGENTS.md §7 makes the wave boundary a verified seam rather than a convention. Prose alone did not hold —
    stale counts, a handoff claiming a closed residual was still open, and a work item whose acceptance criteria
    contradicted a recorded decision all survived several waves. This script checks what can be checked
    mechanically, so the rest of the checklist is about judgement rather than discovery.

    Exits 0 when every check passes, 1 otherwise.

.EXAMPLE
    pwsh -File tools/Verify-SessionSeam.ps1
#>
[CmdletBinding()]
param(
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
$script:Failures = [System.Collections.Generic.List[string]]::new()
$script:Checks = 0

function Test-Seam {
    param([string] $Name, [scriptblock] $Body)

    $script:Checks++
    $problems = @(& $Body | Where-Object { $_ })
    if ($problems.Count -eq 0) {
        Write-Host ("  PASS  {0}" -f $Name) -ForegroundColor Green
        return
    }

    Write-Host ("  FAIL  {0}" -f $Name) -ForegroundColor Red
    foreach ($p in $problems) {
        Write-Host ("          {0}" -f $p) -ForegroundColor DarkYellow
        $script:Failures.Add(("{0}: {1}" -f $Name, $p))
    }
}

function Get-Text {
    param([string] $RelativePath)
    Get-Content -LiteralPath (Join-Path $RepoRoot $RelativePath) -Raw
}

$backlog   = Get-Text 'docs/backlog/backlog-index.md'
$handoff   = Get-Text 'docs/handoff/current-handoff.md'
$history   = Get-Text 'docs/handoff/handoff-history.md'
$validation = Get-Text 'docs/validation/validation-index.md'

Write-Host "Session seam verification ($RepoRoot)" -ForegroundColor Cyan

# 1. Governance documents the seam depends on exist.
Test-Seam 'required artifacts exist' {
    foreach ($required in @(
        'AGENTS.md'
        'README.md'
        'docs/project-specifications.md'
        'docs/framework/templates.md'
        'docs/backlog/backlog-index.md'
        'docs/validation/validation-index.md'
        'docs/handoff/current-handoff.md'
        'docs/handoff/handoff-history.md'
        'docs/handoff/decisions-log.md')) {
        if (-not (Test-Path -LiteralPath (Join-Path $RepoRoot $required))) {
            "missing: $required"
        }
    }
}

# 2. Every relative Markdown link in the documentation resolves.
Test-Seam 'documentation links resolve' {
    $files = @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'docs') -Recurse -Filter '*.md' -File) +
             @(Get-Item -LiteralPath (Join-Path $RepoRoot 'README.md'))
    foreach ($file in $files) {
        $text = Get-Content -LiteralPath $file.FullName -Raw
        foreach ($match in [regex]::Matches($text, '\]\(([^)\s]+?\.(?:md|sql|cs|json|ps1|docx))\)')) {
            $link = $match.Groups[1].Value
            if ($link -match '^[a-z]+://') { continue }
            $target = Join-Path $file.DirectoryName $link
            if (-not (Test-Path -LiteralPath $target)) {
                "{0} -> {1}" -f $file.Name, $link
            }
        }
    }
}

# 3. Session history is append-only and the handoff names its newest entry: one session, one wave, one record.
#    The order is delivery order, not wave order: the backlog has inserted waves ahead of earlier ones more than
#    once (revision 2.1 put `WAVE-1.7` ahead of `WAVE-1.2`, so a correct history runs 1.1, 1.7 … 1.16, 1.2). A
#    monotonic version check would therefore reject a truthful record; what must hold is that rows are appended,
#    never rewritten in place, that a session appears once, and that the newest row is the session the handoff
#    claims to be. A refinement session (`Stage-<X>-Wave-<a>.<b>-Refinement`, the name AGENTS.md §7 prescribes for
#    closing a wave's recorded gaps) is a session of its own and therefore a row of its own.
Test-Seam 'session history is ordered and the handoff matches its newest row' {
    $rows = [regex]::Matches($history, '(?m)^\|\s*(\d{4}-\d{2}-\d{2})\s*\|\s*`Session: Stage-(\d+)-Wave-(\d+)\.(\d+)(?:\.\.(\d+)\.(\d+))?(?:-Refinement)?`') |
        ForEach-Object {
            # A grouped range (`Stage-2-Wave-2.1..2.2`, AGENTS.md §7) names two waves in one session id; the key keeps
            # the whole range so two grouped sessions cannot be mistaken for one.
            $key = '{0}.{1}.{2}' -f $_.Groups[2].Value, $_.Groups[3].Value, $_.Groups[4].Value
            if ($_.Groups[5].Value) {
                $key += '..{0}.{1}' -f $_.Groups[5].Value, $_.Groups[6].Value
            }

            [pscustomobject]@{
                Session = $_.Value -replace '^\|[^|]*\|\s*`Session: ([^`]+)`.*$', '$1'
                Date    = [datetime]::ParseExact($_.Groups[1].Value, 'yyyy-MM-dd', $null)
                Key     = $key
            }
        }

    if ($rows.Count -eq 0) { 'handoff-history.md has no session rows'; return }

    for ($i = 1; $i -lt $rows.Count; $i++) {
        if ($rows[$i].Date -lt $rows[$i - 1].Date) {
            "date goes backwards: {0} follows {1}" -f $rows[$i].Session, $rows[$i - 1].Session
        }
    }

    $duplicates = $rows | Group-Object Session | Where-Object { $_.Count -gt 1 } | ForEach-Object { $_.Name }
    foreach ($duplicate in $duplicates) { "session appears more than once: $duplicate" }

    $session = [regex]::Match($handoff, '\|\s*\*\*Session\*\*\s*\|\s*`Session: ([^`]+)`').Groups[1].Value
    if (-not $session) { 'current-handoff.md has no Session field'; return }
    if ($session -ne $rows[-1].Session) {
        "current-handoff is '{0}' but the newest history row is '{1}'" -f $session, $rows[-1].Session
    }
}

# 4. Every wave section in the backlog has a row in the master table (and vice versa).
Test-Seam 'backlog wave sections and table rows agree' {
    $sections = [regex]::Matches($backlog, '(?m)^#{2,3}\s+(?:Wave\s+(\d+)\.(\d+):|`?WAVE-(\d+)\.(\d+))') |
        ForEach-Object {
            if ($_.Groups[1].Value) { 'WAVE-{0}.{1}' -f $_.Groups[1].Value, $_.Groups[2].Value }
            else { 'WAVE-{0}.{1}' -f $_.Groups[3].Value, $_.Groups[4].Value }
        } |
        Sort-Object -Unique
    $rows = [regex]::Matches($backlog, '(?m)^\|\s*\*\*Stage\s+\d+\*\*\s*\|\s*`(WAVE-\d+\.\d+)`') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique
    foreach ($wave in $sections) {
        if ($rows -notcontains $wave) { "$wave has a section but no master-table row" }
    }
    foreach ($wave in $rows) {
        if ($sections -notcontains $wave) { "$wave has a master-table row but no section" }
    }
}

# 5. A wave marked DONE leaves evidence: a closure record or a validation section.
#    The master row has six columns (Stage | Wave | Name | Epics | Items | Status); the earlier pattern assumed five and
#    silently matched nothing once the item-count column arrived. A grouped session records one validation section for
#    the range (`## WAVE-2.1..2.2`), which is evidence for every wave it names.
Test-Seam 'closed waves have validation evidence' {
    $done = [regex]::Matches(
        $backlog,
        '(?m)^\|\s*\*\*Stage\s+\d+\*\*\s*\|\s*`(WAVE-(\d+)\.(\d+))`\s*\|[^|]*\|[^|]*\|[^|]*\|\s*`DONE`\s*\|') |
        ForEach-Object { [pscustomobject]@{
            Wave  = $_.Groups[1].Value
            Stage = $_.Groups[2].Value
            Index = $_.Groups[3].Value
        } }
    foreach ($wave in $done) {
        $number = '{0}-{1}' -f $wave.Stage, $wave.Index
        $closure = Join-Path $RepoRoot ("docs/handoff/Wave-{0}.md" -f $number)
        $hasValidation = $validation -match ("(?m)^##\s+" + [regex]::Escape($wave.Wave) + "\b")
        $hasGroupedValidation = $validation -match (
            "(?m)^##\s+WAVE-" + $wave.Stage + "\.\d+\.\." + $wave.Stage + "\." + $wave.Index + "\b")
        if (-not (Test-Path -LiteralPath $closure) -and -not $hasValidation -and -not $hasGroupedValidation) {
            "$($wave.Wave) is marked DONE but has neither docs/handoff/Wave-$number.md nor a validation section"
        }
    }
}

# 6. Work-item statuses come from the documented vocabulary.
Test-Seam 'work item statuses use the documented vocabulary' {
    $allowed = @('PROPOSED', 'ANALYZED', 'READY', 'IN PROGRESS', 'VALIDATED', 'DONE')
    $statuses = [regex]::Matches($backlog, '(?m)^\s*\*\s*\*Status\*:\s*`([^`]+)`') +
                [regex]::Matches($backlog, '(?m)^\|\s*`WI-\d{4}`\s*\|[^|]*\|[^|]*\|[^|]*\|\s*`([^`]+)`\s*\|')
    foreach ($match in $statuses) {
        $value = $match.Groups[1].Value
        # A table cell can hold a work-item id (e.g. "superseded by `WI-0055`"); that is not a status.
        if ($value -match '^WI-\d{4}') { continue }
        if ($allowed -notcontains $value) { "unknown status '$value'" }
    }
}

# 7. Secrets stay untracked: .env ignored, .env.example committed.
Test-Seam '.env is untracked and .env.example is tracked' {
    $tracked = & git -C $RepoRoot ls-files '.env'
    if ($tracked) { '.env is tracked by git' }
    $example = & git -C $RepoRoot ls-files '.env.example'
    if (-not $example) { '.env.example is not tracked' }
    $ignored = & git -C $RepoRoot check-ignore '.env'
    if (-not $ignored) { '.env is not gitignored' }
}

Write-Host ""
if ($script:Failures.Count -eq 0) {
    Write-Host ("Seam verified: {0} checks passed." -f $script:Checks) -ForegroundColor Green
    exit 0
}

Write-Host ("Seam broken: {0} problem(s) across {1} checks." -f $script:Failures.Count, $script:Checks) -ForegroundColor Red
exit 1
