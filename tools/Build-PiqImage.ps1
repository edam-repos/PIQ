#requires -Version 7.0
<#
.SYNOPSIS
    Publishes the PIQ Web API and the Blazor WebAssembly client, stages them as one application and builds the runtime
    image from that staging directory (WAVE-3.3, `DEC-121`; client added by `WAVE-3.3-Refinement`, `DEC-124`).

.DESCRIPTION
    The compile cannot happen inside Docker: `src/PIQ.Infrastructure` references the sibling `Edam` checkout,
    which is outside this repository and far too large to send as a build context. So the compile is the
    repository's documented `dotnet publish` for both projects, and the image is the runtime stage only.

    The two publishes are merged the way ASP.NET expects: the API's output at the root and the client's `wwwroot`
    beside it, with the client's `PiqApi:BaseAddress` rewritten to `/` so the served bundle calls the API on the
    origin it was served from (`DEC-124`). The development copy of that file is untouched, so `dotnet run` on
    port 5002 still points at port 5100.

    The script prints the image id, size and digest, and the file counts of both halves, so "the image that was
    proved" is a specific artefact rather than a tag that a later rebuild can move.

    Requires Docker 28+ and a `dotnet` SDK that satisfies `global.json` (11.0.100, `DEC-077`).

.EXAMPLE
    pwsh -File tools/Build-PiqImage.ps1
#>
[CmdletBinding()]
param(
    [string] $Tag = 'piq/webapi:3.3.25',
    [string] $Configuration = 'Release',
    [string] $RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$apiProject = Join-Path $RepoRoot 'src/PIQ.WebAPI/PIQ.WebAPI.csproj'
$clientProject = Join-Path $RepoRoot 'src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj'
$dockerfile = Join-Path $RepoRoot 'deploy/Dockerfile'
$stageDir = Join-Path $RepoRoot '.artifacts/publish/webapi'
$clientDir = Join-Path $RepoRoot '.artifacts/publish/client'

foreach ($required in @($apiProject, $clientProject, $dockerfile)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "missing: $required" }
}

foreach ($directory in @($stageDir, $clientDir)) {
    if (Test-Path -LiteralPath $directory) { Remove-Item -LiteralPath $directory -Recurse -Force }
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

Write-Host "dotnet publish $apiProject -c $Configuration -o $stageDir" -ForegroundColor Cyan
& dotnet publish $apiProject -c $Configuration -o $stageDir --nologo --disable-build-servers -m:1 -nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "the API publish failed with exit code $LASTEXITCODE" }

Write-Host "dotnet publish $clientProject -c $Configuration -o $clientDir" -ForegroundColor Cyan
& dotnet publish $clientProject -c $Configuration -o $clientDir --nologo --disable-build-servers -m:1 -nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "the client publish failed with exit code $LASTEXITCODE" }

$clientWwwroot = Join-Path $clientDir 'wwwroot'
if (-not (Test-Path -LiteralPath (Join-Path $clientWwwroot 'index.html'))) {
    throw "the client publish produced no wwwroot/index.html under $clientWwwroot"
}

$stagedWwwroot = Join-Path $stageDir 'wwwroot'
Copy-Item -LiteralPath $clientWwwroot -Destination $stagedWwwroot -Recurse

# Same-origin: the served bundle calls the API it was served from. The development file keeps its absolute address.
$clientConfiguration = Join-Path $stagedWwwroot 'appsettings.json'
@'
{
  "PiqApi": {
    "BaseAddress": "/"
  }
}
'@ | Set-Content -LiteralPath $clientConfiguration -Encoding utf8

$apiFiles = @(Get-ChildItem -LiteralPath $stageDir -Recurse -File | Where-Object { $_.FullName -notmatch '\\wwwroot\\' })
$bundleFiles = @(Get-ChildItem -LiteralPath $stagedWwwroot -Recurse -File)
$totalBytes = (@($apiFiles) + @($bundleFiles) | Measure-Object -Property Length -Sum).Sum

Write-Host ("Staged {0} API file(s) + {1} client file(s) / {2:N0} B" -f $apiFiles.Count, $bundleFiles.Count, $totalBytes) -ForegroundColor Cyan

# The context is the staged directory: the API, its dependencies and the bundle, and nothing else. The Dockerfile is
# read from the repository so the image's definition is versioned with the code it packages.
Write-Host "docker build -f $dockerfile -t $Tag $stageDir" -ForegroundColor Cyan
& docker build -f $dockerfile -t $Tag $stageDir
if ($LASTEXITCODE -ne 0) { throw "docker build failed with exit code $LASTEXITCODE" }

$inspect = & docker image inspect $Tag --format '{{.Id}}|{{.Size}}|{{index .RepoDigests 0}}'
if ($LASTEXITCODE -ne 0) { throw "docker image inspect failed with exit code $LASTEXITCODE" }

$parts = ($inspect -join '') -split '\|'
Write-Host ""
Write-Host ("Image {0}" -f $Tag) -ForegroundColor Green
Write-Host ("  id      {0}" -f $parts[0])
Write-Host ("  size    {0:N0} B" -f [double]$parts[1])
Write-Host ("  digest  {0}" -f ($(if ($parts.Count -gt 2) { $parts[2] } else { '(local image, no repository digest until it is pushed)' })))
