# NexusWindows for Windows 10/11 (Windows PowerShell 5.1 or PowerShell 7), no administrator rights, nothing else to
# install (no Python, no Node.js, no .NET: the engine is self-contained). Attached to each release with SHA256SUMS.txt
# and its build provenance; download it as a file, check its SHA-256, then run it as a file:
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\get.ps1
# Remove it (declarations removed, files deleted once no session uses them; your routines, logs and the backups of the AI
# apps' files stay): the same with -Remove.
#
# It downloads NexusWindows-win-x64.zip or NexusWindows-win-arm64.zip (this PC's architecture) from the latest
# release, checks it against the release's SHA256SUMS.txt (its build provenance can be checked with
# `gh attestation verify <file> --repo pironjulien/NexusWindows --signer-repo pironjulien/NexusSystem`), installs the
# engine as an immutable version under %USERPROFILE%\.nexus\nexus-windows\native\<sha-256>, then the stable launcher
# %USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe that every client declares (`--mcp --agent claude|codex|antigravity`).
# Running sessions keep their engine; new ones get the new version. Earlier versions go once no running session or
# declaration uses them. Finally the clients found on this PC are declared:
# Claude Code (or its nexus-windows plugin), Claude Desktop, Codex, Antigravity. An entry of your own is kept.
# Run it again to update.
# -UpdateOnly updates an existing engine without creating or changing client declarations. NexusSystem uses this
# for unattended maintenance; -RefreshExistingProfiles also refreshes an already active Antigravity plugin's files.
# NEXUS_PACK=1 (the Nexus pack, get-nexus.ps1): no question, no window; exit code 0 on success; a last
# "NEXUS_PACK_RESULT ..." line.
# NEXUS_RELEASE_TAG: install that release (vX.Y.Z, or a development build vX.Y.Z-dev.N) instead of the latest.
# For tests only: NEXUS_WINDOWS_SOURCE (a local NexusWindows-win-<arch>.zip instead of the latest release) and
# NEXUS_WINDOWS_PROFILE (a throwaway folder used as the user profile: everything is installed and declared there,
# the real profile and the Claude CLI are never touched). A local package aimed at the real profile is refused unless
# -Real is given.
[CmdletBinding()]
param([switch]$Remove, [switch]$Real, [switch]$UpdateOnly, [switch]$RefreshExistingProfiles)

$ErrorActionPreference = 'Stop'
# A Windows PowerShell child of PowerShell 7 inherits Core-only module folders ahead of its own modules.
# Restore this host's built-in modules first (Get-FileHash, Unblock-File...), preserving all other module paths.
if ($PSVersionTable.PSEdition -eq 'Desktop') {
    $desktopModules = Join-Path $PSHOME 'Modules'
    $env:PSModulePath = (@($desktopModules) + @($env:PSModulePath -split ';' | Where-Object {
        $_ -and $_.TrimEnd('\') -ine $desktopModules.TrimEnd('\')
    })) -join ';'
}
$ProgressPreference = 'SilentlyContinue'  # Invoke-WebRequest is many times slower with its progress bar
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

$Repo = 'pironjulien/NexusWindows'
$Pack = $env:NEXUS_PACK -eq '1'
$RefreshAntigravity = $RefreshExistingProfiles -and (-not $Pack -or @($env:NEXUS_PACK_TARGETS -split ',' | ForEach-Object { $_.Trim().ToLowerInvariant() }) -contains 'antigravity')
$Sandbox = [bool]$env:NEXUS_WINDOWS_PROFILE
$ProfileRoot = if ($Sandbox) { $env:NEXUS_WINDOWS_PROFILE } else { $env:USERPROFILE }
$Home_ = Join-Path $ProfileRoot '.nexus\nexus-windows'
$Stable = Join-Path $Home_ 'NexusWindows.exe'
$Arch = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64' -or $env:PROCESSOR_ARCHITEW6432 -eq 'ARM64') { 'arm64' } else { 'x64' }
$Asset = "NexusWindows-win-$Arch.zip"

function Say([string]$Text, [string]$Color = 'Gray') { if (-not $Pack) { Write-Host $Text -ForegroundColor $Color } }
function Sha256([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash }

# The engine files that hold its code, from the names of an engine folder or of its recorded artifacts: the apphost and
# NexusWindows.dll when it is framework-dependent (with .deps.json and .runtimeconfig.json, all three together), or
# NexusWindows.exe alone once compiled ahead of time (Native AOT). Nothing for a partial or unknown set.
function Get-NexusWindowsCodeFiles([string[]]$Names) {
    if ($Names -notcontains 'NexusWindows.exe') { return @() }
    $managed = @('NexusWindows.dll', 'NexusWindows.deps.json', 'NexusWindows.runtimeconfig.json' | Where-Object { $Names -contains $_ }).Count
    if ($managed -eq 3) { return @('NexusWindows.exe', 'NexusWindows.dll') }
    if ($managed -eq 0) { return @('NexusWindows.exe') }
    return @()
}

function Get-LatestTag {
    # NEXUS_RELEASE_TAG (set by NexusSystem for its development channel): that release instead, a stable vX.Y.Z or a
    # development vX.Y.Z-dev.N build, checked against its own SHA256SUMS.txt like any other.
    if ($env:NEXUS_RELEASE_TAG) {
        if ($env:NEXUS_RELEASE_TAG -notmatch '^v\d+\.\d+\.\d+(-dev\.\d+)?$') { throw "NEXUS_RELEASE_TAG is not a release tag: $env:NEXUS_RELEASE_TAG" }
        return $env:NEXUS_RELEASE_TAG
    }
    # From the redirect of github.com/<repo>/releases/latest: no GitHub API (60 anonymous requests an hour per IP).
    try {
        $request = [Net.HttpWebRequest]::Create("https://github.com/$Repo/releases/latest")
        $request.AllowAutoRedirect = $false
        $request.UserAgent = 'NexusWindows-get'
        $response = $request.GetResponse()
        try { $location = $response.Headers['Location'] } finally { $response.Close() }
        if ($location -match '/releases/tag/(v[0-9][^/?#]*)$') { return $Matches[1] }
    } catch { Write-Verbose "Redirect lookup failed: $($_.Exception.Message)" }
    return (Invoke-RestMethod -UseBasicParsing "https://api.github.com/repos/$Repo/releases/latest").tag_name
}

function Get-ExpectedHash([byte[]]$Manifest, [string]$Name) {
    $text = [Text.UTF8Encoding]::new($false, $true).GetString($Manifest).TrimStart([char]0xfeff)
    $expected = $null
    foreach ($line in ($text -split '\r?\n' | Where-Object { $_.Trim() })) {
        if ($line -cnotmatch '^([0-9a-f]{64})\s+\*?(\S+)\s*$') { throw 'SHA256SUMS.txt has an invalid entry: installation refused.' }
        if ($Matches[2] -ceq $Name) {
            if ($expected) { throw "SHA256SUMS.txt lists $Name more than once: installation refused." }
            $expected = $Matches[1]
        }
    }
    if (-not $expected) { throw "$Name is absent from SHA256SUMS.txt: installation refused." }
    return $expected
}

function Write-Json([string]$Path, $Data) {
    $temporary = "$Path.$([guid]::NewGuid().ToString('N')).tmp"
    [IO.File]::WriteAllText($temporary, ($Data | ConvertTo-Json -Depth 8) + "`n", (New-Object Text.UTF8Encoding($false)))
    if (Test-Path -LiteralPath $Path) { [IO.File]::Replace($temporary, $Path, [NullString]::Value) } else { [IO.File]::Move($temporary, $Path) }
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

function Move-StagedFolder([string]$From, [string]$To) {
    Invoke-PastScannerHold { [IO.Directory]::Move($From, $To) }.GetNewClosure() $From $To
}

# A running EXE cannot be overwritten but can be renamed: the new launcher replaces it by ReplaceFile, the running copy
# becomes NexusWindows.exe.old-<guid>, removed by a later run once its session has ended.
function Update-Launcher([string]$Source) {
    $staged = "$Stable.$([guid]::NewGuid().ToString('N')).new"
    Copy-Item -LiteralPath $Source -Destination $staged
    try {
        if (Test-Path -LiteralPath $Stable) {
            if ((Sha256 $Stable) -eq (Sha256 $Source)) { return }
            $aside = Join-Path $Home_ ('NexusWindows.exe.old-' + [guid]::NewGuid().ToString('N'))
            Invoke-PastScannerHold { [IO.File]::Replace($staged, $Stable, $aside) }.GetNewClosure() $staged $Stable -TargetMayExist
        } else { Invoke-PastScannerHold { [IO.File]::Move($staged, $Stable) }.GetNewClosure() $staged $Stable }
    } finally { if (Test-Path -LiteralPath $staged) { Remove-Item -LiteralPath $staged -Force } }
}

function Invoke-Register([string[]]$Arguments, [string]$Executable = $Stable) {
    # The registration runs in the (test) profile: every client path is taken from these variables.
    $saved = @{}
    foreach ($name in 'USERPROFILE', 'APPDATA', 'LOCALAPPDATA', 'CODEX_HOME', 'NEXUS_WINDOWS_NO_CLI') { $saved[$name] = [Environment]::GetEnvironmentVariable($name) }
    try {
        if ($Sandbox) {
            $env:USERPROFILE = $ProfileRoot
            $env:APPDATA = Join-Path $ProfileRoot 'AppData\Roaming'
            $env:LOCALAPPDATA = Join-Path $ProfileRoot 'AppData\Local'
            $env:CODEX_HOME = Join-Path $ProfileRoot '.codex'
            $env:NEXUS_WINDOWS_NO_CLI = '1'
        }
        $output = @(& $Executable @Arguments 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
    } finally { foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) } }
    foreach ($line in $output) { if ($line -notlike 'NEXUS_PACK_RESULT *') { Say "  $line" } }
    return [pscustomobject]@{ Code = $code; Result = @($output | Where-Object { $_ -like 'NEXUS_PACK_RESULT *' } | Select-Object -Last 1) }
}

function Install-NexusWindows {
    $work = Join-Path ([IO.Path]::GetTempPath()) "nexuswindows-$PID-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Force -Path $work | Out-Null
    try {
        if ($env:NEXUS_WINDOWS_SOURCE) {
            $package = (Resolve-Path -LiteralPath $env:NEXUS_WINDOWS_SOURCE).Path
            $tag = 'local'
            Say "Installing NexusWindows from $package..."
        } else {
            $tag = Get-LatestTag
            $base = "https://github.com/$Repo/releases/download/$tag"
            Say "Downloading NexusWindows $tag ($Asset)..." Cyan
            $package = Join-Path $work $Asset
            Invoke-WebRequest -UseBasicParsing "$base/$Asset" -OutFile $package
            $manifest = (Invoke-WebRequest -UseBasicParsing "$base/SHA256SUMS.txt").RawContentStream.ToArray()
            if ((Get-ExpectedHash $manifest $Asset) -ne (Sha256 $package).ToLowerInvariant()) { throw "SHA-256 mismatch for $($Asset): the download is not the published package." }
        }
        $hash = (Sha256 $package).ToLowerInvariant()
        $unpacked = Join-Path $work 'package'
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($package, $unpacked)
        $launcher = Join-Path $unpacked 'NexusWindows.exe'
        $engine = Join-Path $unpacked 'engine'
        foreach ($required in $launcher, (Join-Path $engine 'NexusWindows.exe'), (Join-Path $engine 'garde-fous.json')) {
            if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw 'Not a NexusWindows package.' }
        }
        # A framework-dependent engine runs NexusWindows.dll through its apphost; a Native AOT engine is NexusWindows.exe
        # alone. Host files without the assembly they describe are neither.
        $codeFiles = @(Get-NexusWindowsCodeFiles @(Get-ChildItem -LiteralPath $engine -File | ForEach-Object Name))
        if (-not $codeFiles) { throw 'Not a NexusWindows package.' }
        Get-ChildItem -LiteralPath $unpacked -Recurse -File | Unblock-File

        # 1. Immutable engine version (never rewritten once in place), with the hashes the launcher checks.
        $target = Join-Path $Home_ "native\$hash"
        $version = (Get-Item -LiteralPath (Join-Path $engine 'NexusWindows.exe')).VersionInfo.ProductVersion
        if (-not (Test-Path -LiteralPath (Join-Path $target 'runtime.json'))) {
            if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }  # an interrupted copy
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            # Keep staging short for Windows PowerShell 5.1's legacy path limit; the final hash directory remains immutable.
            $staging = Join-Path $Home_ ('stage-' + [guid]::NewGuid().ToString('N'))
            try {
                Copy-Item -LiteralPath $engine -Destination $staging -Recurse
                $artifacts = [ordered]@{}
                foreach ($file in Get-ChildItem -LiteralPath $staging -File) { $artifacts[$file.Name] = Sha256 $file.FullName }
                $runtime = [ordered]@{ Schema = 2; SourceRoot = "release $tag"; NativeHash = $hash; NativeExecutable = (Join-Path $target 'NexusWindows.exe'); Version = $version; NativeArtifacts = $artifacts }
                Write-Json (Join-Path $staging 'runtime.json') $runtime
                Move-StagedFolder $staging $target
            } finally {
                if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue }
            }
        }
        # -Encoding UTF8: Windows PowerShell 5.1 reads a file without BOM as ANSI, and a profile path with an accent
        # (a user name with "e" acute) came back altered, into installation.json, which the launcher then refused at every start.
        $runtime = Get-Content -LiteralPath (Join-Path $target 'runtime.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        $installedCode = @(Get-NexusWindowsCodeFiles @($runtime.NativeArtifacts.PSObject.Properties | ForEach-Object Name))
        if (-not $installedCode) { throw "Installed engine $target lists an incomplete set of files: delete it and run this again." }
        foreach ($name in $installedCode) {
            if ((Sha256 (Join-Path $target $name)) -ne $runtime.NativeArtifacts.$name) { throw "Installed engine file $name was altered: delete $target and run this again." }
        }
        # Profile refresh uses the immutable package's plugin assets. Validate those too against this verified ZIP;
        # an unchanged engine hash is not proof that a nested guide or manifest has not been edited since installation.
        if ($RefreshAntigravity) {
            $pluginRoot = Join-Path $engine 'plugins\antigravity'
            if (Test-Path -LiteralPath $pluginRoot -PathType Container) {
                foreach ($file in Get-ChildItem -LiteralPath $pluginRoot -Recurse -File) {
                    $relative = $file.FullName.Substring($engine.Length + 1)
                    $installedFile = Join-Path $target $relative
                    if (-not (Test-Path -LiteralPath $installedFile -PathType Leaf) -or (Sha256 $installedFile) -ne (Sha256 $file.FullName)) {
                        throw "Installed plugin asset $relative differs from the verified package: profile refresh refused."
                    }
                }
            }
        }
        # 2. installation.json, then the stable launcher: a new session never pairs the new launcher with an old engine.
        Write-Json (Join-Path $Home_ 'installation.json') $runtime
        Update-Launcher $launcher
        # Earlier engine versions, launchers set aside and leftovers, once nothing runs or declares them (the new
        # engine's --prune-installed, under this installation's mutex); never a reason to fail the installation.
        try { $null = Invoke-Register @('--prune-installed') (Join-Path $target 'NexusWindows.exe') } catch { Say "  Earlier versions not pruned: $($_.Exception.Message)" Yellow }
        Say "NexusWindows $version is in $Home_." Green
    } finally {
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
    # 3. Maintenance never registers clients or creates a plugin. Existing sessions keep their own engine.
    if ($UpdateOnly) {
        if ($RefreshAntigravity) { return Invoke-Register @('--refresh-installed', 'antigravity') }
        return [pscustomobject]@{ Code = 0; Result = @('NEXUS_PACK_RESULT NexusWindows=updated') }
    }
    # A first installation declares the clients found on this PC.
    $registered = Invoke-Register @('--register', 'all')
    if (-not $Pack) {
        Say ''
        Say 'Last step: restart Claude, Codex or Antigravity (or open a new conversation), then ask:' Yellow
        Say '"Open Notepad and write a shopping list: milk, eggs, bread."' Yellow
    }
    return $registered
}

function Remove-NexusWindows {
    $manifest = Join-Path $Home_ 'installation.json'
    # Only what an installation puts there: everything else (state with the learned routines and the logs, backups) is the
    # user's. installation.json first: without it, the next run knows that the declarations are already removed.
    $installed = @(Get-ChildItem -LiteralPath $Home_ -Force -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -in 'native', 'build', 'launcher' -or $_.Name -like 'installation.json*' -or $_.Name -like 'NexusWindows.*' -or $_.Name -like 'stage-*' -or $_.Name -like '.prune-*'
    } | Sort-Object { $_.Name -ne 'installation.json' })
    # An earlier -Remove may have removed the launcher and left only an engine version in use.
    if (-not $installed) { Say 'NexusWindows is not installed.'; return [pscustomobject]@{ Code = 0; Result = @('NEXUS_PACK_RESULT NexusWindows=absent') } }
    # Without installation.json, an earlier -Remove already removed the declarations and left only files in use: the
    # launcher, which needs that file, could no longer run.
    # Without the launcher, the installed engine removes the declarations itself.
    $registrar = $Stable
    if (-not (Test-Path -LiteralPath $Stable) -and (Test-Path -LiteralPath $manifest -PathType Leaf)) { $registrar = [string](Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json).NativeExecutable }
    if (Test-Path -LiteralPath $manifest -PathType Leaf) {
        $removed = if ($registrar -and (Test-Path -LiteralPath $registrar -PathType Leaf)) { Invoke-Register @('--register', 'all', '--remove') $registrar }
        if (-not $removed -or ($removed.Code -and -not $removed.Result)) {
            throw 'Not removed: no working launcher or engine is left, so NexusWindows may still be declared in your AI apps. Run get.ps1 without -Remove to put them back, then with -Remove.'
        }
        if ($removed.Code) { return $removed }
    } else { $removed = [pscustomobject]@{ Code = 0; Result = @('NEXUS_PACK_RESULT NexusWindows=removed') } }
    # Files still used by a running session stay until the next run; everything else goes. An engine version goes
    # executable first: Windows refuses to delete it while a session runs it, and the version then stays complete.
    # Deleted in directory order, it lost runtime.json and its policy under the running engine, and a later
    # installation was left with a folder that was neither usable nor replaced. (Renaming the folder aside first
    # protects nothing: Windows 11 renames a folder whose executable is running.)
    $versions = Join-Path $Home_ 'native'
    $items = @($installed | Where-Object { $_.FullName -ne $versions })
    if (Test-Path -LiteralPath $versions -PathType Container) { $items += @(Get-ChildItem -LiteralPath $versions -Force) }
    foreach ($item in $items) {
        try {
            $engine = Join-Path $item.FullName 'NexusWindows.exe'
            if ($item.PSIsContainer -and (Test-Path -LiteralPath $engine -PathType Leaf)) { Remove-Item -LiteralPath $engine -Force -ErrorAction Stop }
            Remove-Item -LiteralPath $item.FullName -Recurse -Force -ErrorAction Stop
        } catch { Say "Still in use (removed later): $($item.Name)" Yellow }
    }
    if ((Test-Path -LiteralPath $versions -PathType Container) -and -not @(Get-ChildItem -LiteralPath $versions -Force).Count) { [IO.Directory]::Delete($versions) }
    Say 'NexusWindows removed. Your routines, logs and the backups of your AI apps'' files stay in %USERPROFILE%\.nexus.' Green
    return $removed
}

$code = 1
$result = $null
$installationMutex = $null
$installationHeld = $false
try {
    if ($Remove -and $UpdateOnly) { throw '-Remove and -UpdateOnly cannot be combined.' }
    if ($RefreshExistingProfiles -and -not $UpdateOnly) { throw '-RefreshExistingProfiles requires -UpdateOnly.' }
    if ($UpdateOnly -and (-not (Test-Path -LiteralPath $Stable -PathType Leaf) -or -not (Test-Path -LiteralPath (Join-Path $Home_ 'installation.json') -PathType Leaf))) {
        throw '-UpdateOnly requires an existing NexusWindows installation.'
    }
    if ($env:NEXUS_WINDOWS_SOURCE -and -not $Sandbox -and -not $Real) {
        throw 'NEXUS_WINDOWS_SOURCE (a test package) is set but NEXUS_WINDOWS_PROFILE is not: refusing to touch the real profile. Set NEXUS_WINDOWS_PROFILE to a test folder, or pass -Real.'
    }
    if ($env:OS -ne 'Windows_NT') { throw 'NexusWindows runs on Windows 10 or 11 only.' }
    # Same exclusion as the source installer. No concurrent manifest/launcher swap or removal.
    $installationMutex = New-Object Threading.Mutex($false, 'Local\NexusWindows-CommonRuntime')
    # A few seconds: an engine's own hourly prune holds it briefly (InstalledVersions.cs).
    try { $installationHeld = $installationMutex.WaitOne([TimeSpan]::FromSeconds(15)) } catch [Threading.AbandonedMutexException] { $installationHeld = $true }
    if (-not $installationHeld) { throw 'Another NexusWindows installation is in progress; retry later.' }
    $outcome = if ($Remove) { Remove-NexusWindows } else { Install-NexusWindows }
    $code = $outcome.Code
    $result = $outcome.Result
} catch {
    Say "NexusWindows: $($_.Exception.Message)" Red
    if ($Pack) { Write-Host "NexusWindows: $($_.Exception.Message)" }
    $result = 'NEXUS_PACK_RESULT NexusWindows=failed'
    $code = 1
} finally {
    if ($installationHeld) { $installationMutex.ReleaseMutex() }
    if ($installationMutex) { $installationMutex.Dispose() }
}
if ($Pack -and $result) { Write-Output $result }
# Run as a file (-File): its exit code. Dot-sourced or run as a script block: never `exit`, which would close the
# user's window; a failure is an error instead.
if ($PSCommandPath) { exit $code }
if ($code) { throw 'NexusWindows: not installed (see above).' }
