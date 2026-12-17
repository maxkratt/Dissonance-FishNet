<#
.SYNOPSIS
Builds Dissonance-FishNet-<version>.unitypackage from Assets/Dissonance/Integrations/FishNet.

.DESCRIPTION
Packs the files git tracks under Assets/Dissonance/Integrations/FishNet, as they are in the working tree, without needing the
Unity editor. Untracked files are left out, so stage new files before exporting. The archive has one folder per asset GUID,
holding asset, asset.meta and pathname, and installs to the same path in the importing project.

The version is read from the first heading of the integration's CHANGELOG.md.

.PARAMETER OutputPath
Where to write the archive. Defaults to Builds/Dissonance-FishNet-<version>.unitypackage in this repository.
#>
[CmdletBinding()]
param(
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$integrationRoot = 'Assets/Dissonance/Integrations/FishNet'
$changelogPath = Join-Path $repositoryRoot "$integrationRoot/CHANGELOG.md"
$versionMatch = Select-String -Path $changelogPath -Pattern '^## Dissonance for FishNet (\d+\.\d+\.\d+)' | Select-Object -First 1

if (-not $versionMatch)
{
    throw "$changelogPath has no version heading."
}

$version = $versionMatch.Matches[0].Groups[1].Value

if (-not $OutputPath)
{
    $OutputPath = Join-Path $repositoryRoot "Builds/Dissonance-FishNet-$version.unitypackage"
}

$trackedPaths = @(git -C $repositoryRoot ls-files -- "$integrationRoot.meta" $integrationRoot)

if ($LASTEXITCODE -ne 0)
{
    throw "git ls-files failed in $repositoryRoot."
}

$trackedSet = [System.Collections.Generic.HashSet[string]]::new([string[]]$trackedPaths)

foreach ($path in $trackedPaths)
{
    if (-not $path.EndsWith('.meta') -and -not $trackedSet.Contains("$path.meta"))
    {
        throw "$path is tracked without its .meta file."
    }
}

$stagingRoot = Join-Path ([System.IO.Path]::GetTempPath()) "dissonance-fishnet-unitypackage-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $stagingRoot | Out-Null

try
{
    $guids = [System.Collections.Generic.List[string]]::new()
    $pathsByGuid = @{}

    foreach ($metaPath in $trackedPaths | Where-Object { $_.EndsWith('.meta') })
    {
        $assetPath = $metaPath.Substring(0, $metaPath.Length - '.meta'.Length)
        $metaFullPath = Join-Path $repositoryRoot $metaPath
        $guidMatch = Select-String -Path $metaFullPath -Pattern '^guid: ([0-9a-f]{32})$'

        if (-not $guidMatch)
        {
            throw "$metaPath has no guid line."
        }

        $guid = $guidMatch.Matches[0].Groups[1].Value

        if ($pathsByGuid.ContainsKey($guid))
        {
            throw "$assetPath and $($pathsByGuid[$guid]) share the guid $guid."
        }

        $pathsByGuid[$guid] = $assetPath
        $guids.Add($guid)

        $entryRoot = Join-Path $stagingRoot $guid
        New-Item -ItemType Directory -Path $entryRoot | Out-Null
        Copy-Item -LiteralPath $metaFullPath -Destination (Join-Path $entryRoot 'asset.meta')
        [System.IO.File]::WriteAllText((Join-Path $entryRoot 'pathname'), $assetPath)

        $assetFullPath = Join-Path $repositoryRoot $assetPath

        if (Test-Path -LiteralPath $assetFullPath -PathType Leaf)
        {
            Copy-Item -LiteralPath $assetFullPath -Destination (Join-Path $entryRoot 'asset')
        }
    }

    $outputDirectory = Split-Path -Parent $OutputPath
    New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

    if (Test-Path -LiteralPath $OutputPath)
    {
        Remove-Item -LiteralPath $OutputPath
    }

    & "$env:SystemRoot\System32\tar.exe" --format ustar -czf $OutputPath -C $stagingRoot @guids

    if ($LASTEXITCODE -ne 0)
    {
        throw "tar failed with exit code $LASTEXITCODE."
    }

    Write-Host "Wrote $($guids.Count) assets to $OutputPath"
}
finally
{
    Remove-Item -LiteralPath $stagingRoot -Recurse -Force
}
