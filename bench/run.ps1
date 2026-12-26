# Runs the comparison bench (README.md) in a fresh, disposable Windows Sandbox and copies its results here.
# Nothing runs on the host desktop: the sandbox's own window opens on a separate, invisible desktop of this session,
# so the person using the PC keeps their mouse, keyboard and foreground. Requires Windows 11 24H2+ with Windows Sandbox
# enabled (wsb.exe), the .NET SDK of ../global.json, and uv (to fetch Python and Windows-MCP's locked wheels).
param(
    [ValidateRange(1, 50)][int]$Rounds = 5,
    [string]$Tools = 'nexuswindows,cua,windows-mcp',
    [string]$Tasks = '',
    [string]$Stage = (Join-Path $HOME '.nexus\build\nexuswindows-compare'),
    [string]$Results = '',
    [ValidateRange(5, 600)][int]$TimeoutMinutes = 180,
    # A NexusWindows package built locally (commun/package.ps1), to measure a change before its release; its SHA-256
    # is recorded in the results instead of being checked against versions.json.
    [string]$NexusZip = '',
    # Measure a -NexusZip that is not built from this working tree (an older release, on purpose): recorded in the
    # results. Without it the package must carry this tree's source stamp (Test-NexusPackage.ps1).
    [switch]$AllowOtherSource,
    # compare (the three tools on the tasks), elevated (NexusWindows at medium integrity against the apps, elevated in
    # the guest, with NexusFree installed there), pages (the Windows pages campaign of pages.json), pen (the pen probe),
    # waa (the WindowsAgentArena tasks of waa.json and Compare/WaaTasks.cs, the three tools).
    [ValidateSet('compare', 'elevated', 'pages', 'pen', 'vdesk', 'chromium', 'waa', 'edgea11y', 'fgprobe', 'omnibox', 'firstinput')][string]$Suite = 'compare',
    # pages: only these page ids (prefixes) or categories, comma-separated.
    [string]$Only = '',
    # pages: NexusWindows at medium integrity too (the elevated route on administrator tools).
    [switch]$Medium,
    # NexusWindows with a normal user's token (no Administrators group), as a non-elevated AI app runs it on a PC with UAC
    # (the sandbox runs everything else elevated): waa, omnibox.
    [switch]$NormalUser,
    # waa: how each task's application starts. bench: the bench starts it (Process.Start, as before 15/12/2026; the
    # bench's own Alt presses give it a right to the foreground no real start gives). nexus: NexusWindows' launch starts
    # it (Notepad, File Explorer, Settings; NexusWindows only). user: the bench starts it, then the user types in their
    # own window before the task, as on a PC in use (Windows then takes back the application's right to the foreground).
    [ValidateSet('bench', 'nexus', 'user')][string]$WaaStart = 'bench',
    # waa: the tools share one sandbox (before 15/12/2026). By default each tool gets a fresh sandbox of its own.
    [switch]$Together
)
if ($Suite -eq 'elevated') { $Tools = 'nexuswindows-medium' }
if ($Suite -in 'pages', 'pen', 'vdesk', 'chromium', 'edgea11y', 'fgprobe', 'omnibox', 'firstinput') { $Tools = if ($Medium) { 'nexuswindows-medium' } else { 'nexuswindows' } }
if ($NormalUser) { $Tools = 'nexuswindows-user' }
$ErrorActionPreference = 'Stop'
if (-not $Results) { $Results = Join-Path $PSScriptRoot ('results\' + (Get-Date -Format 'yyyy-MM-dd') + $(if ($Suite -ne 'compare') { "-$Suite" })) }
# WindowsAgentArena: one fresh sandbox per tool, then one report. In a shared sandbox a tool runs in the state the
# others leave behind: with Windows-MCP's server alive in the same session, NexusWindows' OK on Folder Options was
# followed by two injected key events (VK 0xB9) and the dialog stayed in front, 4 trials of 4, against 0 of 4 beside
# Cua Driver and 0 alone (14/12/2026); a tool is only judged on a desktop no other tool touched.
if ($Suite -eq 'waa' -and -not $Together -and ($Tools -split ',').Count -gt 1) {
    $ErrorActionPreference = 'Stop'
    $parts = @()
    foreach ($tool in $Tools -split ',') {
        $part = Join-Path $Results "tool-$tool"
        $arguments = @{ Rounds = $Rounds; Tools = $tool; Tasks = $Tasks; Stage = $Stage; Results = $part; TimeoutMinutes = $TimeoutMinutes; Suite = 'waa'; Only = $Only; WaaStart = $WaaStart }
        if ($NexusZip) { $arguments.NexusZip = $NexusZip; $arguments.AllowOtherSource = $AllowOtherSource }
        & $PSCommandPath @arguments
        $parts += $part
    }
    $merged = $null
    foreach ($part in $parts) {
        $run = Get-Content -Raw (Join-Path $part 'results.json') | ConvertFrom-Json
        if (-not $merged) { $merged = $run; $merged.environment | Add-Member -NotePropertyName separateSandboxes -NotePropertyValue $true -Force; continue }
        $merged.trials = @($merged.trials) + @($run.trials)
        foreach ($entry in $run.environment.tools.PSObject.Properties) { $merged.environment.tools | Add-Member -NotePropertyName $entry.Name -NotePropertyValue $entry.Value -Force }
    }
    $merged | ConvertTo-Json -Depth 30 | Set-Content -Encoding utf8 (Join-Path $Results 'results.json')
    & (Join-Path $Stage 'in\compare\NexusCompare.exe') waa-report (Join-Path $Results 'results.json')
    if ($LASTEXITCODE) { throw 'The WindowsAgentArena report failed.' }
    Write-Host "Results: $Results"
    return
}
$versions = Get-Content -Raw (Join-Path $PSScriptRoot 'versions.json') | ConvertFrom-Json
# A local package is measured only if it is built from this working tree (or -AllowOtherSource says otherwise).
$measuredNexus = if ($NexusZip) { & (Join-Path $PSScriptRoot 'Test-NexusPackage.ps1') -Zip $NexusZip -AllowOtherSource:$AllowOtherSource }
$wsb = (Get-Command wsb.exe -ErrorAction SilentlyContinue).Source
if (-not $wsb) { throw 'Windows Sandbox (wsb.exe) is not available: enable the "Windows Sandbox" optional feature.' }
if (@((& $wsb list --raw | ConvertFrom-Json).WindowsSandboxEnvironments).Count -gt 0) { throw 'A Windows Sandbox is already running; it was left untouched.' }

# 1. Inputs, each checked against versions.json.
$in = Join-Path $Stage 'in'
New-Item -ItemType Directory -Force $in, (Join-Path $Stage 'downloads') | Out-Null
$localNexus = $null
foreach ($name in 'nexuswindows', 'cua') {
    $entry = $versions.$name
    if ($name -eq 'nexuswindows' -and $NexusZip) {
        Copy-Item $NexusZip (Join-Path $in 'nexuswindows.zip') -Force
        $localNexus = (Get-FileHash -Algorithm SHA256 $NexusZip).Hash
        continue
    }
    $file = Join-Path $Stage "downloads\$name-$($entry.version).zip"
    if (-not (Test-Path $file)) { Invoke-WebRequest -Uri $entry.url -OutFile $file }
    $hash = (Get-FileHash -Algorithm SHA256 $file).Hash
    if ($hash -ne $entry.sha256.ToUpperInvariant()) { throw "$name download does not match versions.json ($hash)." }
    Copy-Item $file (Join-Path $in "$name.zip") -Force
}
$python = $versions.windowsMcp.python
if (-not (Test-Path (Join-Path $in "python\cpython-$python-windows-x86_64-none\python.exe"))) {
    & uv python install $python --install-dir (Join-Path $in 'python') --no-bin
    if ($LASTEXITCODE) { throw 'uv python install failed.' }
}
$pythonExe = Join-Path $in "python\cpython-$python-windows-x86_64-none\python.exe"
Copy-Item (Join-Path $PSScriptRoot $versions.windowsMcp.lock) (Join-Path $in 'windows-mcp.lock') -Force
& $pythonExe -m pip download -r (Join-Path $in 'windows-mcp.lock') --only-binary=:all: --platform win_amd64 --python-version 3.14 --implementation cp -d (Join-Path $in 'wheels') --quiet --disable-pip-version-check
if ($LASTEXITCODE) { throw 'Downloading the Windows-MCP wheels failed.' }
$compare = Join-Path $in 'compare'
if (Test-Path $compare) { Remove-Item -Recurse -Force $compare }
& dotnet publish (Join-Path $PSScriptRoot 'Compare\Compare.csproj') -c Release -r win-x64 --self-contained -o $compare -p:DebugType=none --nologo -v quiet
if ($LASTEXITCODE) { throw 'dotnet publish failed.' }
Copy-Item (Join-Path $PSScriptRoot 'guest.ps1') $in -Force
# Windows Sandbox ships no Notepad: the host's classic Notepad (a Windows optional feature) is lent to the guest with
# its language resources. It has no Calculator either, and a Store package cannot be installed offline there (its
# framework packages refuse loose-folder registration): the Calculator task is reported as not measured.
$apps = Join-Path $in 'apps'
if (Test-Path $apps) { Remove-Item -Recurse -Force $apps }
New-Item -ItemType Directory "$apps\notepad" | Out-Null
if (Test-Path "$env:SystemRoot\System32\notepad.exe") {
    Copy-Item "$env:SystemRoot\System32\notepad.exe" "$apps\notepad"
    Get-ChildItem "$env:SystemRoot\System32\*\notepad.exe.mui" | ForEach-Object {
        New-Item -ItemType Directory -Force "$apps\notepad\$($_.Directory.Name)" | Out-Null
        Copy-Item $_.FullName "$apps\notepad\$($_.Directory.Name)"
    }
}
Copy-Item (Join-Path $PSScriptRoot 'pages.json') $in -Force
# The WindowsAgentArena suite: the files its task configs download, fetched here (the sandbox has no network) from
# URLs pinned to a commit and checked against waa.json.
$waaFiles = Join-Path $in 'waa'
if ($Suite -eq 'waa') {
    $waa = Get-Content -Raw (Join-Path $PSScriptRoot 'waa.json') | ConvertFrom-Json
    $cache = Join-Path $Stage 'downloads\waa'
    New-Item -ItemType Directory -Force $waaFiles, $cache | Out-Null
    foreach ($item in $waa.files.items) {
        $file = Join-Path $cache $item.as
        if (-not (Test-Path $file)) { Invoke-WebRequest -Uri ($waa.files.base + $item.path) -OutFile $file }
        $hash = (Get-FileHash -Algorithm SHA256 $file).Hash
        if ($hash -ne $item.sha256.ToUpperInvariant()) { throw "WAA file $($item.as) does not match waa.json ($hash)." }
        Copy-Item $file (Join-Path $waaFiles $item.as) -Force
    }
}
# The elevated route needs NexusFree in the guest: this PC's installed release of it, installed there by guest.ps1.
$free = Join-Path $in 'nexusfree'
if (Test-Path $free) { Remove-Item -Recurse -Force $free }
if ($Tools -like '*medium*') {
    $release = Get-ChildItem (Join-Path $HOME '.nexus\nexus-free\releases') -Directory | Sort-Object { [version]$_.Name } | Select-Object -Last 1
    if (-not $release) { throw 'The elevated route needs NexusFree installed on this PC (its release is lent to the guest).' }
    Copy-Item -Recurse $release.FullName $free
}
@{ Rounds = $Rounds; Tools = $Tools; Tasks = $Tasks; Python = $python; Suite = $Suite; Only = $Only; WaaStart = $WaaStart } | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $in 'run.json')

# 2. A fresh sandbox: no network, no clipboard sharing, read-only inputs, one writable output folder.
$out = Join-Path $Stage ('out-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory $out | Out-Null
$x = [Security.SecurityElement]
# The omnibox and firstinput suites also start Chrome and an Electron app: this PC's installed Chrome and
# Antigravity folders are lent read-only to the guest (each runs there on a fresh profile of its own, with no network).
$lent = ''
if ($Suite -in 'omnibox', 'firstinput') {
    foreach ($app in @(@{ Host = Join-Path $env:ProgramFiles 'Google\Chrome\Application'; Guest = 'C:\Bench\chrome' }, @{ Host = Join-Path $env:LOCALAPPDATA 'Programs\antigravity'; Guest = 'C:\Bench\electron' })) {
        if (Test-Path $app.Host) { $lent += "`n    <MappedFolder><HostFolder>$($x::Escape($app.Host))</HostFolder><SandboxFolder>$($app.Guest)</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>" }
    }
}
$config = @"
<Configuration>
  <Networking>Disable</Networking>
  <ClipboardRedirection>Disable</ClipboardRedirection>
  <AudioInput>Disable</AudioInput>
  <VideoInput>Disable</VideoInput>
  <PrinterRedirection>Disable</PrinterRedirection>
  <MemoryInMB>8192</MemoryInMB>
  <MappedFolders>
    <MappedFolder><HostFolder>$($x::Escape($in))</HostFolder><SandboxFolder>C:\Bench\in</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>
    <MappedFolder><HostFolder>$($x::Escape($out))</HostFolder><SandboxFolder>C:\Bench\out</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>$lent
  </MappedFolders>
  <LogonCommand><Command>powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\Bench\in\guest.ps1</Command></LogonCommand>
</Configuration>
"@
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NexusBenchDesktop {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo { public int cb; public string reserved, desktop, title; public int x, y, width, height, xChars, yChars, fill, flags; public short show, reserved2; public IntPtr reserved3, input, output, error; }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo { public IntPtr process, thread; public int processId, threadId; }
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr attributes);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CreateProcess(string application, string commandLine, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInfo info);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    public static uint ForegroundProcess() { uint process; GetWindowThreadProcessId(GetForegroundWindow(), out process); return process; }
    // An invisible desktop of this session: windows created there never show on, or take focus from, the user's desktop.
    public static IntPtr Create(string name) {
        IntPtr desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new InvalidOperationException("CreateDesktop failed: " + Marshal.GetLastWin32Error());
        return desktop;
    }
    public static int Start(string commandLine, string desktop) {
        var startup = new StartupInfo(); startup.cb = Marshal.SizeOf(startup); startup.desktop = "WinSta0\\" + desktop;
        ProcessInfo info;
        if (!CreateProcess(null, commandLine, IntPtr.Zero, IntPtr.Zero, false, 0x08000000, IntPtr.Zero, null, ref startup, out info))
            throw new InvalidOperationException("CreateProcess failed: " + Marshal.GetLastWin32Error());
        CloseHandle(info.thread); CloseHandle(info.process);
        return info.processId;
    }
}
'@
$desktopName = 'NexusCompareSandbox'
$desktop = [NexusBenchDesktop]::Create($desktopName)
$id = $null
try {
    $id = ((& $wsb start --config $config --raw) | ConvertFrom-Json).Id
    if (-not $id) { throw 'wsb start returned no sandbox id.' }
    # The sandbox signs its user in (and runs guest.ps1) only once a client connects: connect from the invisible desktop.
    [void][NexusBenchDesktop]::Start("`"$wsb`" connect --id $id", $desktopName)
    Write-Host "Sandbox $id started; results in $out"
    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    $done = Join-Path $out 'done.json'
    $logged = 0
    # Proof for the host: the foreground is sampled every 250 ms; a sandbox window in front would be counted.
    $samples = 0
    $sandboxInFront = 0
    while (-not (Test-Path $done)) {
        if ((Get-Date) -gt $deadline) { throw "The sandbox run timed out; partial output kept in $out" }
        if (@((& $wsb list --raw | ConvertFrom-Json).WindowsSandboxEnvironments).Count -eq 0) { throw "The sandbox stopped before the bench ended; partial output kept in $out" }
        $progress = Join-Path $out 'run\progress.log'
        if (Test-Path $progress) {
            $lines = @(Get-Content $progress)
            $lines | Select-Object -Skip $logged | ForEach-Object { Write-Host $_ }
            $logged = $lines.Count
        }
        for ($i = 0; $i -lt 20; $i++) {
            $samples++
            $owner = Get-Process -Id ([NexusBenchDesktop]::ForegroundProcess()) -ErrorAction SilentlyContinue
            if ($owner -and $owner.ProcessName -like 'WindowsSandbox*') { $sandboxInFront++ }
            Start-Sleep -Milliseconds 250
        }
    }
    $result = Get-Content -Raw $done | ConvertFrom-Json
    if (-not $result.Success) { throw "The bench failed in the sandbox: $($result.Error) (exit $($result.ExitCode)); see $out" }
} finally {
    if ($id) { & $wsb stop --id $id | Out-Null }
    [void][NexusBenchDesktop]::CloseDesktop($desktop)
}

# 3. Results next to this script: raw trials, summary, the tools' own tool lists, and the exact versions used.
New-Item -ItemType Directory -Force $Results | Out-Null
foreach ($file in 'results.json', 'summary.md', "$Suite.json", 'pages.jsonl', 'progress.log') {
    if (Test-Path (Join-Path $out "run\$file")) { Copy-Item (Join-Path $out "run\$file") $Results -Force }
}
if (Test-Path (Join-Path $out 'run\pages')) { Copy-Item -Recurse (Join-Path $out 'run\pages') $Results -Force }
if (Test-Path (Join-Path $out 'run\waa-uia')) { Copy-Item -Recurse (Join-Path $out 'run\waa-uia') $Results -Force }
Get-ChildItem (Join-Path $out 'run') -Filter 'tools-*.json' | Copy-Item -Destination $Results -Force
Get-ChildItem (Join-Path $out 'run') -Filter 'logs-*.txt' | Copy-Item -Destination $Results -Force
Copy-Item (Join-Path $PSScriptRoot 'versions.json') $Results -Force
if ($measuredNexus) {
    # The package actually measured: its commit, whether its sources had uncommitted changes, their hash, its SHA-256.
    $copy = Get-Content -Raw (Join-Path $Results 'versions.json') | ConvertFrom-Json
    $copy | Add-Member -NotePropertyName nexuswindowsMeasured -NotePropertyValue ($measuredNexus | ConvertFrom-Json) -Force
    $copy | ConvertTo-Json -Depth 10 | Set-Content -Encoding utf8 (Join-Path $Results 'versions.json')
}
if ($localNexus) { @{ NexusWindowsLocalPackageSha256 = $localNexus } | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $Results 'local-nexuswindows.json') }
@{ ForegroundSamples = $samples; SandboxWindowInFront = $sandboxInFront } | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $Results 'host.json')
if ($sandboxInFront) { Write-Warning "A sandbox window was in front of the host desktop in $sandboxInFront of $samples samples." }
Write-Host "Results: $Results"
