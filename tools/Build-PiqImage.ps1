#requires -Version 7.0
<#
.SYNOPSIS
    Publishes the PIQ Web API and builds the runtime image from the publish output (WAVE-3.3, `DEC-121`).

.DESCRIPTION
    The compile cannot happen inside Docker: `src/PIQ.Infrastructure` references the sibling `Edam` checkout,
    which is outside this repository and far too large to send as a build context. So the compile is the
    repository's documented `dotnet publish` and the image is the runtime stage only.

    The script prints the image id, size and digest, so "the image that was proved" is a specific artefact
    rather than a tag that a later rebuild can move.

    Requires Docker 28+ and a `dotnet` SDK that satisfies `global.json` (11.0.100, `DEC-077`).

.EXAMPLE
    pwsh -File tools/Build-PiqImage.ps1
#>
[CmdletBinding()]
param(
    [string] $Tag = 'piq/webapi:3.3.0',
    [string] $Configuration = 'Release',
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $RepoRoot 'src/PIQ.WebAPI/PIQ.WebAPI.csproj'
$dockerfile = Join-Path $RepoRoot 'deploy/Dockerfile'
$publishDir = Join-Path $RepoRoot '.artifacts/publish/webapi'

foreach ($required in @($project, $dockerfile)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "missing: $required" }
}

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

New-Item -ItemType Directory -Path $publishDir -Force | Out-Null

Write-Host "dotnet publish $project -c $Configuration -o $publishDir" -ForegroundColor Cyan
& dotnet publish $project -c $Configuration -o $publishDir --nologo --disable-build-servers -m:1 -nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$published = @(Get-ChildItem -LiteralPath $publishDir -Recurse -File)
$publishedBytes = ($published | Measure-Object -Property Length -Sum).Sum
Write-Host ("Published {0} files / {1:N0} B" -f $published.Count, $publishedBytes) -ForegroundColor Cyan

# The context is the publish output: nothing else can enter the image. The Dockerfile is read from the
# repository so the image's definition is versioned with the code it packages.
Write-Host "docker build -f $dockerfile -t $Tag $publishDir" -ForegroundColor Cyan
& docker build -f $dockerfile -t $Tag $publishDir
if ($LASTEXITCODE -ne 0) { throw "docker build failed with exit code $LASTEXITCODE" }

$inspect = & docker image inspect $Tag --format '{{.Id}}|{{.Size}}|{{index .RepoDigests 0}}'
if ($LASTEXITCODE -ne 0) { throw "docker image inspect failed with exit code $LASTEXITCODE" }

$parts = ($inspect -join '') -split '\|'
Write-Host ""
Write-Host ("Image {0}" -f $Tag) -ForegroundColor Green
Write-Host ("  id      {0}" -f $parts[0])
Write-Host ("  size    {0:N0} B" -f [double]$parts[1])
Write-Host ("  digest  {0}" -f ($(if ($parts.Count -gt 2) { $parts[2] } else { '(local image, no repository digest until it is pushed)' })))
