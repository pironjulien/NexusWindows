# The source stamp of an engine package: the commit, whether the engine's sources differ from it, and a hash of those
# sources as they are on disk (committed or not). package.ps1 writes it into each zip (source.json); bench/run.ps1
# refuses to measure a -NexusZip whose stamp does not match the working tree, so that a bench never measures an older
# package than the code it is meant to judge (15/12/2026: a package build that failed beside a test run left the previous
# package in place, and a whole WindowsAgentArena verification measured it).
# Prints the stamp as JSON: { commit, dirty, sourceHash }.
[CmdletBinding()]
param([string]$Root = '')
$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 has no $PSScriptRoot in a parameter's default value.
if (-not $Root) { $Root = Split-Path -Parent $PSScriptRoot }
$Root = (Resolve-Path -LiteralPath $Root).Path
# What the engine package is built from (package.ps1): the engine, the launcher, the shared policy and the Antigravity
# plugin; build output folders are not sources.
$parts = @('commun\engine', 'commun\launcher', 'commun\garde-fous.json', 'plugin\antigravity')
$files = foreach ($part in $parts) {
    $path = Join-Path $Root $part
    if (Test-Path -LiteralPath $path -PathType Leaf) { Get-Item -LiteralPath $path }
    elseif (Test-Path -LiteralPath $path) { Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object { $_.FullName.Substring($path.Length) -notmatch '\\(bin|obj)\\' } }
}
$sha = [Security.Cryptography.SHA256]::Create()
$stream = New-Object IO.MemoryStream
# Ordinal order: the same in Windows PowerShell 5.1 (run.ps1) and PowerShell 7 (the release workflow).
$names = [string[]]@($files | ForEach-Object { $_.FullName.Substring($Root.Length + 1).Replace('\', '/') })
[Array]::Sort($names, [StringComparer]::Ordinal)
foreach ($name in $names) {
    $file = Get-Item -LiteralPath (Join-Path $Root $name)
    $relative = [Text.Encoding]::UTF8.GetBytes($name + "`n")
    $stream.Write($relative, 0, $relative.Length)
    # Line endings normalized byte by byte (CR before LF dropped): a checkout with CRLF and one with LF hash the same,
    # and a binary file is never decoded (Windows PowerShell 5.1 and PowerShell 7 decode invalid UTF-8 differently).
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    for ($i = 0; $i -lt $bytes.Length; $i++) { if (-not ($bytes[$i] -eq 13 -and $i + 1 -lt $bytes.Length -and $bytes[$i + 1] -eq 10)) { $stream.WriteByte($bytes[$i]) } }
}
$hash = ([BitConverter]::ToString($sha.ComputeHash($stream.ToArray())) -replace '-').ToLowerInvariant()
$commit = ''; $dirty = $false
# Outside a Git checkout (or without git) the stamp has no commit; git's own complaints are not errors here.
if ((Get-Command git -ErrorAction SilentlyContinue) -and (& { $ErrorActionPreference = 'Continue'; & git -C $Root rev-parse --is-inside-work-tree 2>$null }) -eq 'true') {
    $commit = (& git -C $Root rev-parse HEAD 2>$null) -join ''
    $dirty = [bool]((& git -C $Root status --porcelain -- @parts 2>$null) -join '')
}
[ordered]@{ commit = $commit; dirty = $dirty; sourceHash = $hash } | ConvertTo-Json -Compress
