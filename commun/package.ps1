# Release files (run by the release workflow, or by hand to try get.ps1 on a local package):
#   NexusWindows-win-x64.zip, NexusWindows-win-arm64.zip  NexusWindows.exe (stable launcher, Native AOT) + engine\ (the
#       engine compiled ahead of time as one NexusWindows.exe, the shared policy and the Antigravity plugin): what
#       get.ps1 installs;
#   nexus-windows-claude.mcpb, nexus-windows-claude-arm64.mcpb   Claude Desktop extension, x64 and ARM64 engines;
#   get.ps1                                              the installer, attested with the packages.
# Builds go to %USERPROFILE%\.nexus\build\nexuswindows\package; nothing is written to the source tree.
[CmdletBinding()]
param([Parameter(Mandatory)] [string]$Version, [Parameter(Mandatory)] [string]$Out, [string[]]$Runtimes = @('win-x64', 'win-arm64'), [switch]$NoMcpb)
$ErrorActionPreference = 'Stop'
# A relative -Out is the caller's folder, whichever PowerShell runs the build.
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
# The build needs PowerShell 7 (15/12/2026: started from Windows PowerShell 5.1 it failed). From Windows PowerShell it
# runs again, with the same parameters, under PowerShell 7 (pwsh), and says so.
if ($PSVersionTable.PSVersion.Major -lt 7) {
    $pwsh = Get-Command pwsh -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $pwsh) { throw "commun/package.ps1 needs PowerShell 7 (pwsh), not found: install it (winget install Microsoft.PowerShell) and run it again." }
    Write-Host "commun/package.ps1: Windows PowerShell $($PSVersionTable.PSVersion) started it; it runs again under PowerShell 7 ($($pwsh.Source))."
    function Quote([string]$text) { "'" + $text.Replace("'", "''") + "'" }
    $call = "& $(Quote $PSCommandPath) -Version $(Quote $Version) -Out $(Quote $Out) -Runtimes @($(($Runtimes | ForEach-Object { Quote $_ }) -join ', '))"
    if ($NoMcpb) { $call += ' -NoMcpb' }
    & $pwsh.Source -NoProfile -NoLogo -NonInteractive -ExecutionPolicy Bypass -EncodedCommand ([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes("$call; exit `$LASTEXITCODE")))
    exit $LASTEXITCODE
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
. (Join-Path $PSScriptRoot 'package-output.ps1')
$root =Split-Path -Parent $PSScriptRoot
$work = Join-Path $env:USERPROFILE ".nexus\build\nexuswindows\package\$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$Out = (Resolve-Path -LiteralPath $Out).Path
# A reused folder: the previous run's packages and checksums are removed first (package-output.ps1).
Clear-PackageOutput -Out $Out
$written = [Collections.Generic.List[string]]::new()
# Native AOT finds the C++ linker through vswhere, which is not on PATH outside a developer prompt.
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if (Test-Path -LiteralPath $vswhere) { $env:PATH = "$env:PATH;$vswhere" }
# The sources this package is built from (source-stamp.ps1), taken before the build: bench/run.ps1 measures a package
# only if they are still those of the working tree.
$stamp = & (Join-Path $PSScriptRoot 'source-stamp.ps1') -Root $root
try {
    foreach ($rid in $Runtimes) {
        $stage = Join-Path $work $rid
        $engine = Join-Path $stage 'engine'
        # Native AOT: one NexusWindows.exe (about 14 MB instead of 78 MB, twice as fast to start), no assembly or host file.
        & dotnet publish (Join-Path $root 'commun\engine\NexusWindows.Engine.csproj') -c Release -r $rid -o $engine `
            -p:PublishAot=true -p:AssemblyName=NexusWindows -p:DebugType=none "-p:BaseIntermediateOutputPath=$work\obj-engine-$rid\" "-p:BaseOutputPath=$work\bin-engine-$rid\" --nologo
        if ($LASTEXITCODE) { throw "Engine build failed ($rid)." }
        & dotnet publish (Join-Path $root 'commun\launcher\NexusWindows.Launcher.csproj') -c Release -r $rid -o (Join-Path $work "launcher-$rid") `
            -p:DebugType=none "-p:BaseIntermediateOutputPath=$work\obj-launcher-$rid\" "-p:BaseOutputPath=$work\bin-launcher-$rid\" --nologo
        if ($LASTEXITCODE) { throw "Launcher build failed ($rid)." }
        Copy-Item (Join-Path $work "launcher-$rid\NexusWindows.exe") $stage
        Copy-Item (Join-Path $root 'commun\garde-fous.json') $engine
        $plugin = Join-Path $engine 'plugins\antigravity'
        # plugin\ serves the three AI apps; only its Antigravity part ships with the engine (Claude Code and Codex
        # read plugin\ itself through the NexusSystem catalog).
        Copy-Item (Join-Path $root 'plugin\antigravity') $plugin -Recurse
        $actual = (Get-Item (Join-Path $engine 'NexusWindows.exe')).VersionInfo.ProductVersion
        if ($actual -ne $Version) { throw "The engine says version $actual, not $Version." }
        $managed = @('NexusWindows.dll', 'NexusWindows.deps.json', 'NexusWindows.runtimeconfig.json' | Where-Object { Test-Path -LiteralPath (Join-Path $engine $_) })
        if ($managed) { throw "The engine was not compiled ahead of time ($rid): $($managed -join ', ')." }
        [IO.File]::WriteAllText((Join-Path $stage 'source.json'), $stamp)
        $zip = Join-Path $Out "NexusWindows-$rid.zip"
        [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
        $written.Add($zip)
    }
    if (-not $NoMcpb) {
        foreach ($rid in $Runtimes) {
            $mcpb = Join-Path $work "mcpb-$rid"
            Copy-Item (Join-Path $root 'claude\mcpb') $mcpb -Recurse
            $manifest = Get-Content (Join-Path $mcpb 'manifest.json') -Raw | ConvertFrom-Json
            if ($manifest.version -ne $Version) { throw "claude/mcpb/manifest.json has version $($manifest.version), not $Version." }
            # Only the manifest and the icon come from claude\mcpb; server\ is this architecture's engine without the
            # Antigravity plugin. The x64 file keeps the name NexusSystem and the MCP registry use.
            Get-ChildItem -LiteralPath $mcpb -Force | Where-Object Name -notin 'manifest.json', 'icon.png' | Remove-Item -Recurse -Force
            Copy-Item (Join-Path $work "$rid\engine") (Join-Path $mcpb 'server') -Recurse
            Remove-Item (Join-Path $mcpb 'server\plugins') -Recurse -Force
            $name = if ($rid -eq 'win-x64') { 'nexus-windows-claude.mcpb' } else { "nexus-windows-claude-$($rid -replace '^win-').mcpb" }
            # A .mcpb is a plain ZIP of that folder (manifest.json at its root), packed here without Node.js; the checks the
            # mcpb CLI made are the ones that matter for this manifest: required fields and an entry point that exists.
            foreach ($field in 'manifest_version', 'name', 'display_name', 'description') { if (-not $manifest.$field) { throw "claude/mcpb/manifest.json has no $field." } }
            if (-not $manifest.author.name -or $manifest.server.type -ne 'binary' -or -not $manifest.server.mcp_config.command) { throw 'claude/mcpb/manifest.json: author, binary server or command missing.' }
            if (-not (Test-Path -LiteralPath (Join-Path $mcpb $manifest.server.entry_point) -PathType Leaf)) { throw "The extension has no $($manifest.server.entry_point)." }
            $file = Join-Path $Out $name
            [IO.Compression.ZipFile]::CreateFromDirectory($mcpb, $file, [IO.Compression.CompressionLevel]::Optimal, $false)
            $written.Add($file)
        }
    }
    Copy-Item (Join-Path $root 'get.ps1') $Out
    $written.Add((Join-Path $Out 'get.ps1'))
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-PackageChecksums -Out $Out -Files $written
