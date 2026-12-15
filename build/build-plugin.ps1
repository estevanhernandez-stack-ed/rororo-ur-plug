#requires -Version 7.0
<#
.SYNOPSIS
    Build the RoRoRo Ur Plug release artifacts into ./artifacts/.

.DESCRIPTION
    A release carries four assets, at the URLs RoRoRo's installer reads:
        <release>/manifest.json
        <release>/manifest.sha256
        <release>/plugin.zip
        <release>/icon.png
    manifest.sha256 is the lowercase SHA-256 of plugin.zip on a single line,
    with no newline. plugin.zip holds the runnable EXE, manifest.json, icon.png
    and all dependencies at its root. RoRoRo refuses to extract a zip whose
    hash does not match.

    icon.png is attached to the release as its own asset so that Ur Plug's own
    card (and RoRoRo's) can show it without downloading the zip.

    Runs locally and in CI.

.PARAMETER Configuration
    Build configuration. Default: Release.

.PARAMETER Runtime
    Target runtime identifier. Default: win-x64.

.PARAMETER SelfContained
    Bundle the .NET runtime. Default: true, because a clan member cannot be
    assumed to have .NET 10 installed system-wide.
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [bool]$SelfContained = $true
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path "$PSScriptRoot/.."
$artifacts = Join-Path $root "artifacts"
$publish = Join-Path $artifacts "publish"

Write-Host "[build-plugin] root: $root"
Write-Host "[build-plugin] configuration: $Configuration | runtime: $Runtime | self-contained: $SelfContained"

if (Test-Path $artifacts) {
    Write-Host "[build-plugin] clearing $artifacts"
    Remove-Item $artifacts -Recurse -Force
}
New-Item $artifacts -ItemType Directory -Force | Out-Null

Write-Host "[build-plugin] publishing..."
dotnet publish "$root/Ur-Plug.csproj" `
    -c $Configuration `
    -r $Runtime `
    --self-contained $SelfContained `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed (exit $LASTEXITCODE)" }

# The manifest and icon sit at the zip root, where RoRoRo's installer looks.
Copy-Item "$root/manifest.json" "$publish/manifest.json" -Force
Copy-Item "$root/icon.png" "$publish/icon.png" -Force

# Debug symbols are not needed at runtime.
Get-ChildItem -Path $publish -Filter "*.pdb" -Recurse | Remove-Item -Force

Write-Host "[build-plugin] creating plugin.zip..."
$zip = Join-Path $artifacts "plugin.zip"
Compress-Archive -Path "$publish/*" -DestinationPath $zip -Force
Write-Host ("[build-plugin] plugin.zip: {0:N2} MB" -f ((Get-Item $zip).Length / 1MB))

Write-Host "[build-plugin] computing SHA-256..."
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
[System.IO.File]::WriteAllText((Join-Path $artifacts "manifest.sha256"), $hash)
Write-Host "[build-plugin] sha256: $hash"

Copy-Item "$root/manifest.json" (Join-Path $artifacts "manifest.json") -Force
Copy-Item "$root/icon.png" (Join-Path $artifacts "icon.png") -Force

Write-Host ""
Write-Host "[build-plugin] artifacts ready:"
Get-ChildItem $artifacts -File | ForEach-Object {
    Write-Host ("  {0}  ({1:N2} KB)" -f $_.Name, ($_.Length / 1KB))
}
