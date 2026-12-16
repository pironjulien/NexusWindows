# Runs several waa.ps1 runs one after the other, detached from the app that starts it, and resumable.
#
#   waa-chain.ps1 -Start -Runs 'full-normal|-Mode full -BudgetUsd 70','full-strict|-Mode full -Strict -BudgetUsd 70'
#
# -Start relaunches this script through WMI (Win32_Process.Create, conhost --headless: no window), so the chain
# survives the app or the terminal that started it; the WSL distro stays up as long as its wsl.exe is attached.
# Run again with the same arguments = resume: a run whose summary shows every planned task evaluated is skipped, the
# others are resumed by waa.ps1 (same run name). One chain at a time (a lock file); the log and the lock are kept in
# ~\.nexus\waa (outside AppData: a packaged app's writes there are invisible to the detached process).
[CmdletBinding()]
param(
    # "name|waa.ps1 arguments", in order.
    [Parameter(Mandatory)][string[]]$Runs,
    [switch]$Start
)
$ErrorActionPreference = 'Stop'
$home_ = Join-Path $HOME '.nexus\waa'
New-Item -ItemType Directory -Force $home_ | Out-Null
$log = Join-Path $home_ 'chain.log'
$lock = Join-Path $home_ 'chain.lock'

if ($Start) {
    $quoted = ($Runs | ForEach-Object { "'" + ($_ -replace "'", "''") + "'" }) -join ','
    $command = "conhost.exe --headless pwsh -NoProfile -Command `"& '$PSCommandPath' -Runs $quoted *>> '$log'`""
    $r = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $command; CurrentDirectory = $PSScriptRoot }
    if ($r.ReturnValue -ne 0) { throw "Win32_Process.Create failed ($($r.ReturnValue))" }
    "Chain started (process $($r.ProcessId)); log: $log"
    return
}

if (Test-Path $lock) {
    $other = [int](Get-Content -Raw $lock)
    if (Get-Process -Id $other -ErrorAction SilentlyContinue) { throw "A chain is already running (process $other)." }
}
Set-Content -LiteralPath $lock -Value $PID -NoNewline
try {
    foreach ($entry in $Runs) {
        $name, $rest = $entry -split '\|', 2
        $summary = Join-Path $PSScriptRoot "results\$name\summary.json"
        if (Test-Path $summary) {
            $s = Get-Content -Raw $summary | ConvertFrom-Json
            if ($s.tasks_evaluated -ge $s.tasks_planned -and $s.tasks_planned -gt 0) { "$(Get-Date -f s) $name complete, skipped"; continue }
        }
        "$(Get-Date -f s) $name : waa.ps1 -Run $name $rest"
        $argList = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'waa.ps1'), '-Run', $name) + ($rest -split '\s+' | Where-Object { $_ })
        & pwsh @argList
        "$(Get-Date -f s) $name ended (exit $LASTEXITCODE)"
    }
} finally {
    Remove-Item -LiteralPath $lock -ErrorAction SilentlyContinue
}
