# Is this NexusWindows package (-NexusZip) built from the code the bench is meant to judge? (15/12/2026: a package build
# that failed beside a test run left the previous package in place, and a whole WindowsAgentArena verification measured
# it.) Reads the package's source stamp (source.json, written by commun/package.ps1) and refuses, before any sandbox:
# - a package without a stamp (built before 3.20.7, a downloaded release), unless -AllowOtherSource says so;
# - a package whose sources differ from the working tree's (commun/source-stamp.ps1: hash of the engine's sources,
#   committed or not);
# - a package stamped clean on another commit than HEAD;
# - a package older than the last commit of the engine's sources.
# Prints the measured stamp as JSON (with the package's SHA-256), for the results' versions.json.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Zip, [string]$Root = '', [switch]$AllowOtherSource)
$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 has no $PSScriptRoot in a parameter's default value.
if (-not $Root) { $Root = Split-Path -Parent $PSScriptRoot }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$Zip = (Resolve-Path -LiteralPath $Zip).Path
# Through .NET, not Get-FileHash: a Windows PowerShell started from PowerShell 7 inherits a module path where
# Get-FileHash does not load.
$file = [IO.File]::OpenRead($Zip)
try { $sha256 = ([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($file)) -replace '-').ToLowerInvariant() } finally { $file.Dispose() }
$archive = [IO.Compression.ZipFile]::OpenRead($Zip)
try {
    $entry = $archive.Entries | Where-Object FullName -eq 'source.json' | Select-Object -First 1
    $stamp = if ($entry) { $reader = New-Object IO.StreamReader($entry.Open()); try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() } }
} finally { $archive.Dispose() }
if (-not $stamp) {
    if (-not $AllowOtherSource) { throw "The package $Zip has no source stamp (source.json): it was not built by this tree's commun/package.ps1. Rebuild it, or pass -AllowOtherSource to measure an older release on purpose." }
    return [ordered]@{ sha256 = $sha256; commit = $null; dirty = $null; sourceHash = $null; otherSource = $true } | ConvertTo-Json -Compress
}
if (-not $AllowOtherSource) {
    $current = & (Join-Path (Split-Path -Parent $PSScriptRoot) 'commun\source-stamp.ps1') -Root $Root | ConvertFrom-Json
    if ($stamp.sourceHash -ne $current.sourceHash) {
        throw "The package $Zip was built from other engine sources than the working tree's (package $($stamp.commit)$(if ($stamp.dirty) { ' with changes' }), tree $($current.commit)$(if ($current.dirty) { ' with changes' })): rebuild it with commun/package.ps1."
    }
    if (-not $stamp.dirty -and $current.commit -and $stamp.commit -ne $current.commit) {
        throw "The package $Zip is stamped with commit $($stamp.commit), not HEAD ($($current.commit)): rebuild it with commun/package.ps1."
    }
    $last = if ($current.commit) { (& git -C $Root log -1 --format=%ct -- commun/engine commun/launcher commun/garde-fous.json plugin/antigravity 2>$null) -join '' }
    if ($last -and (Get-Item -LiteralPath $Zip).LastWriteTimeUtc -lt [DateTimeOffset]::FromUnixTimeSeconds([long]$last).UtcDateTime) {
        throw "The package $Zip is older than the last commit of the engine's sources: rebuild it with commun/package.ps1."
    }
}
[ordered]@{ sha256 = $sha256; commit = $stamp.commit; dirty = $stamp.dirty; sourceHash = $stamp.sourceHash; otherSource = [bool]$AllowOtherSource } | ConvertTo-Json -Compress
