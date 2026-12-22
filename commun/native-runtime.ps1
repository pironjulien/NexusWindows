# Single C# runtime of the three adapters. No AppData path (MSIX virtualization), no Codex cache.
# Engine immutable by fingerprint (native\<sha-256>), then the STABLE launcher %USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe
# that every declaration names: it starts the engine named by installation.json (commun\launcher).
$nexusWindowsSource = Split-Path -Parent $PSScriptRoot
$nexusWindowsRuntimeHome = Join-Path $env:USERPROFILE '.nexus\nexus-windows'
$nexusWindowsManifest = Join-Path $nexusWindowsRuntimeHome 'installation.json'
$nexusWindowsLauncher = Join-Path $nexusWindowsRuntimeHome 'NexusWindows.exe'

function Write-NexusWindowsJson([string]$Path, $Data) {
    New-Item -ItemType Directory -Path (Split-Path -Parent $Path) -Force | Out-Null
    $temporary = $Path + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    try { [IO.File]::WriteAllText($temporary, ($Data | ConvertTo-Json -Depth 16) + "`n", [Text.UTF8Encoding]::new($false)); Move-Item -LiteralPath $temporary -Destination $Path -Force }
    finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force } }
}
function Get-NexusWindowsNativeHash {
    $lines = @(Get-ChildItem -LiteralPath (Join-Path $nexusWindowsSource 'commun\engine') -File | Sort-Object Name | ForEach-Object { $_.Name + ':' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash })
    $lines += 'garde-fous.json:' + (Get-FileHash -LiteralPath (Join-Path $nexusWindowsSource 'commun\garde-fous.json') -Algorithm SHA256).Hash
    $lines += 'publish:AssemblyName=NexusWindows;Release;net11.0-windows'
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($lines -join "`n"))).ToLowerInvariant()
}
function Test-NexusWindowsRuntime($Manifest) {
    if ($null -eq $Manifest -or $Manifest.Schema -ne 2 -or $Manifest.NativeHash -cnotmatch '^[a-f0-9]{64}$') { return $false }
    $expected = Join-Path $nexusWindowsRuntimeHome "native\$($Manifest.NativeHash)\NexusWindows.exe"
    if ([IO.Path]::GetFullPath($Manifest.NativeExecutable) -ine [IO.Path]::GetFullPath($expected)) { return $false }
    $artifacts = $Manifest.NativeArtifacts
    # Two engine layouts: framework-dependent (apphost NexusWindows.exe + NexusWindows.dll, .deps.json, .runtimeconfig.json,
    # all three together) or Native AOT (NexusWindows.exe alone holds the code). A partial set is neither.
    $managed = @('NexusWindows.dll','NexusWindows.deps.json','NexusWindows.runtimeconfig.json' | Where-Object { $null -ne $artifacts.$_ }).Count
    if ($managed -notin 0, 3) { return $false }
    foreach ($required in 'NexusWindows.exe','garde-fous.json') { if ($null -eq $artifacts.$required) { return $false } }
    foreach ($artifact in $artifacts.PSObject.Properties) {
        if ($artifact.Name -in '.','..' -or $artifact.Name.IndexOfAny([char[]]'/\') -ge 0 -or $artifact.Value -cnotmatch '^[A-Fa-f0-9]{64}$') { return $false }
        $path = Join-Path (Split-Path -Parent $expected) $artifact.Name
        if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ine $artifact.Value) { return $false }
    }
    return $true
}
function Get-NexusWindowsNativeRuntime {
    if (-not (Test-Path -LiteralPath $nexusWindowsManifest)) { throw 'Common runtime missing: run NexusWindows/install.ps1.' }
    $runtime = Get-Content -LiteralPath $nexusWindowsManifest -Raw | ConvertFrom-Json
    if (-not (Test-NexusWindowsRuntime $runtime)) { throw 'Common runtime incomplete or altered.' }
    $runtime
}
function Get-NexusWindowsLauncherHash {
    $lines = @(Get-ChildItem -LiteralPath (Join-Path $nexusWindowsSource 'commun\launcher') -File | Sort-Object Name | ForEach-Object { $_.Name + ':' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash })
    $lines += 'publish:framework-dependent single file;' + [Runtime.InteropServices.RuntimeInformation]::OSArchitecture
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($lines -join "`n"))).ToLowerInvariant()
}
# Antivirus and indexing services open freshly written executables for a moment to scan them. While they do, the folder
# holding them cannot be renamed, and a file opened without delete sharing cannot be renamed either: once, on a fresh
# GitHub Windows runner, such a rename failed with "being used by another process" and passed when run again (seen in
# NexusAGYmail's get.ps1). Only that external, transient hold (sharing, lock or access violation while the staged item is
# still there) is waited out, at most 10 s; any other error, or a longer hold, fails.
function Invoke-PastScannerHold([scriptblock]$Rename, [string]$Staged, [string]$Target, [switch]$TargetMayExist) {
    $transient = 0x80070020, 0x80070021, 0x80070005  # ERROR_SHARING_VIOLATION, ERROR_LOCK_VIOLATION, ERROR_ACCESS_DENIED
    for ($attempt = 1; ; $attempt++) {
        try { & $Rename; return }
        catch {
            $failure = $_.Exception
            while ($failure.InnerException -and $failure -is [Management.Automation.MethodInvocationException]) { $failure = $failure.InnerException }
            $held = ($failure -is [IO.IOException] -or $failure -is [UnauthorizedAccessException]) -and
                ($transient -contains $failure.HResult) -and (Test-Path -LiteralPath $Staged) -and
                ($TargetMayExist -or -not (Test-Path -LiteralPath $Target))
            if (-not $held -or $attempt -ge 40) { throw "Cannot move $Staged to $($Target): $($failure.Message)" }
            Start-Sleep -Milliseconds 250
        }
    }
}

# Replaces the stable launcher while MCP sessions may run it: a running EXE cannot be overwritten or deleted, but it can
# be renamed. The new copy is staged beside it, then swapped in by ReplaceFile (the running one becomes a .old-<guid>
# file, freed when its session ends and removed at a later pass). Sessions already started keep their engine.
function Update-NexusWindowsLauncher([string]$Source, [string]$Target) {
    $directory = Split-Path -Parent $Target
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $staged = "$Target.$([guid]::NewGuid().ToString('N')).new"
    Copy-Item -LiteralPath $Source -Destination $staged
    try {
        if (Test-Path -LiteralPath $Target) {
            $aside = Join-Path $directory ('NexusWindows.exe.old-' + [guid]::NewGuid().ToString('N'))
            Invoke-PastScannerHold { [IO.File]::Replace($staged, $Target, $aside) }.GetNewClosure() $staged $Target -TargetMayExist
        } else { Invoke-PastScannerHold { [IO.File]::Move($staged, $Target) }.GetNewClosure() $staged $Target }
    } finally { if (Test-Path -LiteralPath $staged) { Remove-Item -LiteralPath $staged -Force } }
    foreach ($old in Get-ChildItem -LiteralPath $directory -Filter 'NexusWindows.exe.old-*' -File) {
        try { Remove-Item -LiteralPath $old.FullName -Force -ErrorAction Stop } catch { } # still running: next pass
    }
}
function Install-NexusWindowsLauncher([switch]$CheckOnly) {
    $hash = Get-NexusWindowsLauncherHash
    $built = Join-Path $nexusWindowsRuntimeHome "launcher\$hash\NexusWindows.exe"
    if (-not (Test-Path -LiteralPath $built -PathType Leaf)) {
        if ($CheckOnly) { throw 'Stable launcher differs from the sources.' }
        $rid = if ([Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') { 'win-arm64' } else { 'win-x64' }
        $build = Join-Path $nexusWindowsRuntimeHome ("build\launcher-$hash-" + [guid]::NewGuid().ToString('N'))
        & dotnet publish (Join-Path $nexusWindowsSource 'commun\launcher\NexusWindows.Launcher.csproj') -c Release -r $rid -o "$build\publish" `
            -p:PublishAot=false -p:PublishSingleFile=true -p:SelfContained=false -p:DebugType=none "-p:BaseIntermediateOutputPath=$build\obj\" "-p:BaseOutputPath=$build\bin\" --nologo | Out-Host
        if ($LASTEXITCODE -or -not (Test-Path -LiteralPath "$build\publish\NexusWindows.exe")) { throw 'Stable launcher build failed.' }
        New-Item -ItemType Directory -Path (Split-Path -Parent $built) -Force | Out-Null
        Move-Item -LiteralPath "$build\publish\NexusWindows.exe" -Destination $built
        Remove-Item -LiteralPath $build -Recurse -Force -ErrorAction SilentlyContinue
    }
    $current = if (Test-Path -LiteralPath $nexusWindowsLauncher) { (Get-FileHash -LiteralPath $nexusWindowsLauncher -Algorithm SHA256).Hash } else { '' }
    if ($current -ne (Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash) {
        if ($CheckOnly) { throw "Stable launcher not aligned: $nexusWindowsLauncher" }
        Update-NexusWindowsLauncher $built $nexusWindowsLauncher
    }
    $nexusWindowsLauncher
}
function Install-NexusWindowsNativeRuntime([switch]$CheckOnly) {
    $mutex = [Threading.Mutex]::new($false, 'Local\NexusWindows-CommonRuntime')
    $held = $false
    try {
        # A few seconds: an engine's own hourly prune holds it briefly (InstalledVersions.cs).
        try { $held = $mutex.WaitOne([TimeSpan]::FromSeconds(15)) } catch [Threading.AbandonedMutexException] { $held = $true }
        if (-not $held) { throw 'A common engine installation is already running.' }
        $hash = Get-NexusWindowsNativeHash
        $target = Join-Path $nexusWindowsRuntimeHome "native\$hash"
        $versionManifest = Join-Path $target 'runtime.json'
        $runtime = if (Test-Path -LiteralPath $versionManifest) { Get-Content -LiteralPath $versionManifest -Raw | ConvertFrom-Json } else { $null }
        if ($null -eq $runtime -or $runtime.NativeHash -cne $hash -or -not (Test-NexusWindowsRuntime $runtime)) {
            if ($CheckOnly) { throw 'Common runtime differs from the sources.' }
            if (Test-Path -LiteralPath $target) { throw "Immutable runtime incomplete or altered: $target. An existing binary is never rewritten." }
            $build = Join-Path $nexusWindowsRuntimeHome ("build\$hash-" + [guid]::NewGuid().ToString('N'))
            $output = Join-Path $build 'publish'
            & dotnet publish (Join-Path $nexusWindowsSource 'commun\engine\NexusWindows.Engine.csproj') -c Release -o $output '-p:AssemblyName=NexusWindows' "-p:BaseIntermediateOutputPath=$build\obj\" "-p:MSBuildProjectExtensionsPath=$build\obj\" "-p:BaseOutputPath=$build\bin\" --nologo | Out-Host
            if ($LASTEXITCODE) { throw 'Common engine build failed.' }
            Copy-Item -LiteralPath (Join-Path $nexusWindowsSource 'commun\garde-fous.json') -Destination $output
            $artifacts = [ordered]@{}
            foreach ($file in Get-ChildItem -LiteralPath $output -File) { $artifacts[$file.Name] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
            $runtime = [pscustomobject]@{ Schema=2; SourceRoot=$nexusWindowsSource; NativeHash=$hash; NativeExecutable=(Join-Path $target 'NexusWindows.exe'); Version='3.23.0'; NativeArtifacts=[pscustomobject]$artifacts }
            Write-NexusWindowsJson (Join-Path $output 'runtime.json') $runtime
            New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
            # Both resolved paths are within the explicitly named common runtime directory.
            if (-not ([IO.Path]::GetFullPath($output)).StartsWith(([IO.Path]::GetFullPath($nexusWindowsRuntimeHome) + '\'), [StringComparison]::OrdinalIgnoreCase) -or -not ([IO.Path]::GetFullPath($target)).StartsWith(([IO.Path]::GetFullPath($nexusWindowsRuntimeHome) + '\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Runtime path outside the common runtime directory.' }
            Move-Item -LiteralPath $output -Destination $target
            # The build's obj\ and bin\ (about 4 MB) are left behind otherwise; the engine's prune removes what remains.
            Remove-Item -LiteralPath $build -Recurse -Force -ErrorAction SilentlyContinue
            if (-not (Test-NexusWindowsRuntime $runtime)) { throw 'Common engine artifact check failed.' }
        }
        if (-not $CheckOnly) { $runtime.SourceRoot = $nexusWindowsSource; Write-NexusWindowsJson $nexusWindowsManifest $runtime }
        else { $installed = Get-NexusWindowsNativeRuntime; if ($installed.NativeHash -cne $hash) { throw 'Common manifest not aligned.' } }
        # installation.json first, then the launcher: a new session never starts the new launcher on the old engine.
        $runtime | Add-Member -NotePropertyName StableExecutable -NotePropertyValue (Install-NexusWindowsLauncher -CheckOnly:$CheckOnly) -Force
        # Earlier versions and leftovers, once nothing runs or declares them (the engine's --prune-installed, under this
        # mutex); only for the real runtime home, whose profile the engine reads.
        if (-not $CheckOnly -and [IO.Path]::GetFullPath($nexusWindowsRuntimeHome) -ieq [IO.Path]::GetFullPath((Join-Path $env:USERPROFILE '.nexus\nexus-windows'))) {
            try { & $runtime.NativeExecutable --prune-installed | Out-Host } catch { Write-Warning "Earlier versions not pruned: $($_.Exception.Message)" }
        }
        $runtime
    } finally { if ($held) { $mutex.ReleaseMutex() }; $mutex.Dispose() }
}
