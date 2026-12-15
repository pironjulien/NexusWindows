# Runs inside the disposable Windows Sandbox, as its logon command (Windows PowerShell 5.1, the sandbox's own).
# C:\Bench\in is read-only (tools, wheels, the bench), C:\Bench\out is the only folder the guest writes to the host.
# The sandbox has no network: every tool was downloaded and checked by run.ps1 on the host.
$ErrorActionPreference = 'Stop'
$in = 'C:\Bench\in'
$out = 'C:\Bench\out'
function Write-Phase([string]$Phase) {
    "$((Get-Date).ToString('o')) $Phase" | Out-File -Append -Encoding utf8 (Join-Path $out 'guest.log')
}
try {
    Write-Phase 'logon'
    # Smart App Control of the guest (inherited from the host image) judges unsigned or little-known programs by cloud
    # reputation and blocked Python on one run of 13/12/2026: it is turned off in this disposable guest only, for
    # the three tools alike, so a run never depends on a reputation verdict. The host is not touched.
    $policy = 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy'
    $before = (Get-ItemProperty -LiteralPath $policy -Name VerifiedAndReputablePolicyState -ErrorAction SilentlyContinue).VerifiedAndReputablePolicyState
    New-ItemProperty -Path $policy -Name VerifiedAndReputablePolicyState -Value 0 -PropertyType DWord -Force | Out-Null
    & "$env:WINDIR\System32\CiTool.exe" --refresh | Out-Null
    Write-Phase "smart app control in guest: $before -> 0 (CiTool exit $LASTEXITCODE)"
    $run = Get-Content -Raw (Join-Path $in 'run.json') | ConvertFrom-Json
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $tools = 'C:\Tools'
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $in 'nexuswindows.zip'), "$tools\NexusWindows")
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $in 'cua.zip'), "$tools\Cua")
    Copy-Item -Recurse (Join-Path $in 'compare') "$tools\Compare"
    Write-Phase 'tools extracted'

    # The elevated suite: NexusFree, installed for this account as a person would (its SYSTEM task included).
    if (Test-Path (Join-Path $in 'nexusfree\NexusFree.exe')) {
        & (Join-Path $in 'nexusfree\NexusFree.exe') --install --apply 2>&1 | Out-File -Encoding utf8 (Join-Path $out 'nexusfree.log')
        Write-Phase "nexusfree install exit $LASTEXITCODE"
        & "$env:USERPROFILE\.nexus\nexus-free\NexusFree.exe" --status 2>&1 | Out-File -Append -Encoding utf8 (Join-Path $out 'nexusfree.log')
    }
    if ($run.Tools -notlike '*windows-mcp*') { $skipPython = $true }
    # Windows-MCP: Python 3.14 and its locked dependencies, installed offline with their hashes checked.
    if (-not $skipPython) {
    $python = Get-ChildItem (Join-Path $in 'python') -Directory | Where-Object Name -like "cpython-$($run.Python)-*" | Select-Object -First 1
    & (Join-Path $python.FullName 'python.exe') -m venv "$tools\WindowsMcp"
    if ($LASTEXITCODE) { throw 'venv failed' }
    & "$tools\WindowsMcp\Scripts\python.exe" -m pip install --no-index --find-links (Join-Path $in 'wheels') --require-hashes -r (Join-Path $in 'windows-mcp.lock') --quiet --disable-pip-version-check 2>&1 |
        Out-File -Encoding utf8 (Join-Path $out 'pip.log')
    if ($LASTEXITCODE) { throw 'pip install failed (pip.log)' }
    # Its consent dialog counts down 10 s before each control period, for a person to refuse; nobody answers here.
    New-Item -ItemType Directory -Force "$env:USERPROFILE\.windows-mcp" | Out-Null
    Set-Content -Encoding utf8 "$env:USERPROFILE\.windows-mcp\config.toml" "[control]`nconsent_countdown_seconds = 0`n"
    Write-Phase 'windows-mcp installed'
    }

    # Lent app (run.ps1): the host's Notepad. Calculator is measured only if the sandbox image has it.
    if (Test-Path (Join-Path $in 'apps\notepad\notepad.exe')) { Copy-Item -Recurse (Join-Path $in 'apps\notepad') "$tools\Notepad" }
    $calculator = if (Get-AppxPackage -Name Microsoft.WindowsCalculator) { 'true' } else { 'false' }
    $arguments = @('run', '--out', "$out\run", '--rounds', "$($run.Rounds)",
        '--nexus', "$tools\NexusWindows\engine\NexusWindows.exe",
        '--cua', "$tools\Cua\cua-driver.exe",
        '--wmcp', "$tools\WindowsMcp\Scripts\python.exe",
        '--notepad', "$tools\Notepad\notepad.exe", '--calculator', $calculator,
        '--tools', $run.Tools)
    if ($run.Tasks) { $arguments += @('--tasks', $run.Tasks) }
    if ($run.Suite -and $run.Suite -ne 'elevated') { $arguments += @('--suite', $run.Suite) }
    if ($run.Suite -eq 'pages') { $arguments += @('--catalog', (Join-Path $in 'pages.json')) }
    if ($run.Suite -eq 'waa') { $arguments += @('--waa-files', (Join-Path $in 'waa')) }
    if ($run.Only) { $arguments += @('--only', $run.Only) }
    if ($run.WaaStart) { $arguments += @('--waa-start', $run.WaaStart) }
    # Windows' own logon task rgnupdt.exe opens a console window shortly after logon (both release-gate runs of 3.20.1
    # counted it as a foreground change in their first minute): the bench starts once it is gone (60 s at most).
    $settle = [Diagnostics.Stopwatch]::StartNew(); $seen = $false
    while ($settle.Elapsed.TotalSeconds -lt 60) {
        $running = [bool](Get-Process rgnupdt -ErrorAction SilentlyContinue)
        if ($running) { $seen = $true } elseif ($seen -or $settle.Elapsed.TotalSeconds -ge 45) { break }
        Start-Sleep -Milliseconds 500
    }
    Write-Phase "logon settled after $([int]$settle.Elapsed.TotalSeconds) s (rgnupdt seen: $seen)"
    Write-Phase ('bench: ' + ($arguments -join ' '))
    $bench = Start-Process -FilePath "$tools\Compare\NexusCompare.exe" -ArgumentList $arguments -PassThru -Wait
    Write-Phase "bench exit $($bench.ExitCode)"
    @{ Success = ($bench.ExitCode -eq 0); ExitCode = $bench.ExitCode } | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $out 'done.json')
} catch {
    Write-Phase "error: $_"
    @{ Success = $false; Error = "$_" } | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $out 'done.json')
}
