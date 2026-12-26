# Runs several waa.ps1 runs one after the other, detached from the app that starts it, and resumable.
#
#   waa-chain.ps1 -Start -KeyFile <file> -Runs 'full-normal|-Mode full -BudgetUsd 70','full-strict|-Mode full -Strict -BudgetUsd 70'
#   waa-chain.ps1 -Stop          # the running chain stops before its next task (summary written), then before its next run
#
# -Start relaunches this script through WMI (Win32_Process.Create, conhost --headless: no window), so the chain
# survives the app or the terminal that started it; the WSL distro stays up as long as its wsl.exe is attached.
# Run again with the same arguments = resume: a run whose summary shows every planned task evaluated is skipped, the
# others are resumed by waa.ps1 (same run name). One chain at a time (a lock file); the log, the lock and the stop file
# are kept in -StateDir, ~\.nexus\waa by default (outside AppData: a packaged app's writes there are invisible to the
# detached process).
#
# The chain goes on to the next run only when a run ended normally (waa.ps1 exit 0) or at its spending cap (exit 2).
# It stops, saying why, when a run was stopped on request (3), when the API refused the key or the account (4), on any
# other error (1: container error, docker stop...), when a gated run (-Gate) misses its bar, and when the stop file is
# touched (-Stop): a stop file older than the chain's start is a former stop, already obeyed (audit of 18/12/2026:
# « docker stop » ended a run and the chain started the next one at once).
#
# -CarryOver: what a run of the chain left unspent under its cap (its cap minus its ledger) is added to the next run's
# cap; the caps' sum is never exceeded.
[CmdletBinding(DefaultParameterSetName = 'Run')]
param(
    # "name|waa.ps1 arguments", in order; the arguments carry the run's own cap (-BudgetUsd).
    [Parameter(Mandatory, ParameterSetName = 'Run')][string[]]$Runs,
    [Parameter(ParameterSetName = 'Run')][switch]$Start,
    # "name=minimum score": after that run, the chain goes on only if every planned task was evaluated, the score is at
    # least the minimum, and no false success came right after a NexusWindows ✓ (summary.json axes).
    [Parameter(ParameterSetName = 'Run')][string[]]$Gate = @(),
    [Parameter(ParameterSetName = 'Run')][switch]$CarryOver,
    # The file that holds the API key, handed to every run (waa.ps1 -KeyFile). Not needed by replays.
    [Parameter(ParameterSetName = 'Run')][string]$KeyFile = '',
    [Parameter(Mandatory, ParameterSetName = 'Stop')][switch]$Stop,
    [string]$StateDir = (Join-Path $HOME '.nexus\waa')
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $StateDir | Out-Null
$log = Join-Path $StateDir 'chain.log'
$lock = Join-Path $StateDir 'chain.lock'
$stopFile = Join-Path $StateDir 'chain.stop'
# The process named by the lock, only if it is the one that wrote it: after a power cut or a reboot, that number may
# belong to any program started since, and the chain would never resume.
function Get-ChainProcess {
    if (-not (Test-Path -LiteralPath $lock)) { return $null }
    $p = Get-Process -Id ([int](Get-Content -Raw -LiteralPath $lock)) -ErrorAction SilentlyContinue
    if ($p -and $p.StartTime -and $p.StartTime -le (Get-Item -LiteralPath $lock).LastWriteTime) { $p } else { $null }
}

if ($Stop) {
    # Touched, never deleted: its time says which chain it stops.
    Set-Content -LiteralPath $stopFile -Value (Get-Date -Format s) -NoNewline
    if (Get-ChainProcess) { "Stop requested: the running run ends before its next task, then the chain stops (log: $log)." }
    else { 'Stop file written; no chain is running.' }
    return
}

# Absolute: the detached chain does not start in the caller's folder.
if ($KeyFile) { $KeyFile = (Resolve-Path -LiteralPath $KeyFile).ProviderPath }

if ($Start) {
    $quoted = ($Runs | ForEach-Object { "'" + ($_ -replace "'", "''") + "'" }) -join ','
    $extra = ''
    if ($Gate) { $extra += ' -Gate ' + (($Gate | ForEach-Object { "'" + ($_ -replace "'", "''") + "'" }) -join ',') }
    if ($CarryOver) { $extra += ' -CarryOver' }
    if ($KeyFile) { $extra += " -KeyFile '$($KeyFile -replace "'", "''")'" }
    $extra += " -StateDir '$($StateDir -replace "'", "''")'"
    $command = "conhost.exe --headless pwsh -NoProfile -Command `"& '$PSCommandPath' -Runs $quoted$extra *>> '$log'`""
    $r = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $command; CurrentDirectory = $PSScriptRoot }
    if ($r.ReturnValue -ne 0) { throw "Win32_Process.Create failed ($($r.ReturnValue))" }
    "Chain started (process $($r.ProcessId)); log: $log; stop it with: pwsh -NoProfile -File '$PSCommandPath' -Stop"
    return
}

if ($other = Get-ChainProcess) { throw "A chain is already running (process $($other.Id))." }
$chainStarted = Get-Date
function Test-StopRequested { (Test-Path -LiteralPath $stopFile) -and (Get-Item -LiteralPath $stopFile).LastWriteTime -ge $chainStarted }
function Read-Summary([string]$name) {
    $path = Join-Path $PSScriptRoot "results\$name\summary.json"
    if (Test-Path $path) { Get-Content -Raw $path | ConvertFrom-Json } else { $null }
}
function Get-Cap([string]$arguments) {
    if ($arguments -match '-BudgetUsd\s+([0-9.]+)') { [double]$Matches[1] } else { $null }
}
$gates = @{}
foreach ($g in $Gate) { $n, $m = $g -split '=', 2; $gates[$n.Trim()] = [double]$m }
Set-Content -LiteralPath $lock -Value $PID -NoNewline
# The PC does not go to sleep while the chain runs (it sleeps after 3 minutes without a user, and a run lasts 4 hours):
# this process's own power request, gone with it; no setting changed, the screen may switch off.
$power = Add-Type -Name ChainPower -Namespace NexusWaa -PassThru -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);'
if ($power::SetThreadExecutionState([uint32]2147483649) -eq 0) { "$(Get-Date -f s) warning: the PC could not be kept awake (SetThreadExecutionState failed)" }
$exit = 0
try {
    $unspent = 0.0
    foreach ($entry in $Runs) {
        $name, $rest = $entry -split '\|', 2
        $cap = Get-Cap $rest
        $s = Read-Summary $name
        $complete = $s -and $s.tasks_evaluated -ge $s.tasks_planned -and $s.tasks_planned -gt 0
        if (-not $complete) {
            if (Test-StopRequested) { "$(Get-Date -f s) stop requested (stop file $stopFile): the chain stops before $name"; $exit = 3; break }
            $arguments = $rest
            if ($CarryOver -and $null -ne $cap -and $unspent -gt 0) {
                $grown = [Math]::Round($cap + $unspent, 2)
                $arguments = $rest -replace '-BudgetUsd\s+[0-9.]+', "-BudgetUsd $grown"
                "$(Get-Date -f s) $name : cap $cap `$ + $([Math]::Round($unspent, 2)) `$ left unspent by the runs before = $grown `$"
            }
            "$(Get-Date -f s) $name : waa.ps1 -Run $name $arguments"
            $argList = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'waa.ps1'), '-Run', $name) + ($arguments -split '\s+' | Where-Object { $_ }) +
                @('-StopFile', $stopFile, '-StopAfter', [string]([DateTimeOffset]$chainStarted).ToUnixTimeSeconds())
            if ($KeyFile) { $argList += '-KeyFile', $KeyFile }
            & pwsh @argList
            $code = $LASTEXITCODE
            "$(Get-Date -f s) $name ended (exit $code)"
            switch ($code) {
                0 { }
                2 { "$(Get-Date -f s) $name stopped at its spending cap: not a final score; the chain goes on" }
                3 { "$(Get-Date -f s) $name stopped on request: the chain stops"; $exit = 3 }
                4 { "$(Get-Date -f s) $name : the API refused the key or the account (no credit, key refused or expired): the chain stops"; $exit = 4 }
                default { "$(Get-Date -f s) $name ended in error (exit $code): the chain stops; fix it, then the same command resumes"; $exit = 1 }
            }
            if ($exit) { break }
            $s = Read-Summary $name
        } else { "$(Get-Date -f s) $name complete, skipped" }
        # What this run left under its cap goes to the next one (its ledger, resumes included; no summary: nothing).
        # Kept as the caps so far minus the ledgers so far: a run that spends what was carried to it uses it up.
        if ($null -ne $cap) { $spent = if ($s) { [double]$s.cost_total_usd } else { $cap }; $unspent = [Math]::Max(0.0, [double]($unspent + $cap - $spent)) }
        if ($gates.ContainsKey($name)) {
            $min = $gates[$name]
            $checked = $s -and $s.axes -and $null -ne $s.axes.false_successes_after_check
            $after = if ($checked) { [int]$s.axes.false_successes_after_check } else { 0 }
            $why = if (-not $s) { 'no summary' }
                   elseif (-not $checked) { 'its summary does not count the false successes after a NexusWindows ✓ (summarize.py older than the gate)' }
                   elseif ($s.tasks_evaluated -lt $s.tasks_planned) { "only $($s.tasks_evaluated) of $($s.tasks_planned) tasks evaluated" }
                   elseif ([double]$s.score -lt $min) { "score $($s.score), under $min" }
                   elseif ($after -gt 0) { "$after false success(es) right after a NexusWindows ✓ (" + (($s.tasks | Where-Object { $_.false_success -and $_.done_after_check } | ForEach-Object { "$($_.domain)/$($_.task)" }) -join ', ') + ')' }
                   else { $null }
            if ($why) { "$(Get-Date -f s) gate after $name not met: $why. The chain stops before the paid runs; read results\$name\summary.md"; $exit = 5; break }
            "$(Get-Date -f s) gate after $name met: score $($s.score)/$($s.tasks_planned), every task evaluated, no false success after a NexusWindows ✓"
        }
    }
} finally {
    [void]$power::SetThreadExecutionState([uint32]2147483648)
    Remove-Item -LiteralPath $lock -ErrorAction SilentlyContinue
}
exit $exit
