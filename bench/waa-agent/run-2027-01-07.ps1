# The WindowsAgentArena runs of 7 January 2027 (the API credit of 200 $ renewed that day), in one command, detached and
# resumable (waa-chain.ps1: the same command again resumes what is not finished):
#
#   pwsh -NoProfile -File bench\waa-agent\run-2027-01-07.ps1
#
# In order of priority, each with its own spending cap (the ledger of each run, resumes included):
#   1. a rehearsal (the 12 rehearsal tasks, normal mode): the release pinned in waa.ps1 works end to end;   5 $
#   2. the full run, strict background mode (154 tasks; 0.37 $ a task with 3.20.12): the score that carries the
#      product's promise (never the user's mouse, keyboard or screen), so it is paid for first (Julien, 17/12/2026);  65 $
#   3. the full run, normal mode (0.31 $ a task measured with 3.20.13);                                      60 $
#   4. the control run: the arena's own Navi agent, same model, no NexusWindows (0.36 $ a task measured);    65 $
# 195 $ in all, under the 200 $. A run that reaches its cap stops with its summary written; the next one starts. If the
# credit runs short, the order above is the priority: never a partial score presented as final.
#
# -DryRun goes through everything but the model, the same day or any day before: the date rule, the key (present, not
# shown, not past its expiry on 15 January 2027), the pinned release (waa.ps1's version and SHA-256 against the
# release's SHA256SUMS.txt), the plan (order, caps, total), then the same chain with each run replaced by a replay of
# one recorded task (VM start from the golden image, NexusWindows pinned, the arena's loop and evaluator, results
# saved), then the same chain again, which must skip every run (resume). The control run (Navi) is started with a key
# the API refuses: no model call, but its VM, its Chrome task's preparation and its declared deviations are checked.
# Every run, control included, must declare the bench's changes to the arena's setup (summarize.py) and none may stall.
param([switch]$Force, [switch]$DryRun)
$ErrorActionPreference = 'Stop'
$KeyExpires = [datetime]'2027-01-15'
$CreditDay = [datetime]'2027-01-07'
$waa = Join-Path $PSScriptRoot 'waa.ps1'
$version = (Select-String -Path $waa -Pattern "^\`$NexusVersion = '([0-9.]+)'").Matches[0].Groups[1].Value
$sha = (Select-String -Path $waa -Pattern "^\`$NexusSha256 = '([0-9a-f]{64})'").Matches[0].Groups[1].Value
$keyFile = (Select-String -Path $waa -Pattern '\[string\]\$KeyFile = "(.+)"').Matches[0].Groups[1].Value -replace '\$env:OneDrive', $env:OneDrive
# name | waa.ps1 arguments | cap: in order of priority (the strict full run first: the product's promise).
$plan = @(
    @{ Name = "r20-$version-normal"; Args = '-Mode rehearsal'; Cap = 5 },
    @{ Name = "jan-full-strict-$version"; Args = '-Mode full -Strict'; Cap = 65 },
    @{ Name = "jan-full-normal-$version"; Args = '-Mode full'; Cap = 60 },
    @{ Name = 'jan-full-control'; Args = '-Mode full -Control'; Cap = 65 }
)
$total = ($plan | Measure-Object -Property Cap -Sum).Sum
if ($total -gt 195) { throw "Caps add up to $total `$, over the 195 `$ kept under the 200 `$ credit." }
if ((Get-Date) -ge $KeyExpires) { throw "The API key expired on $($KeyExpires.ToString('dd/MM/yyyy')): a new key is needed (NexusSecure)." }

if ($DryRun) {
    $ok = { param($what) Write-Host "OK  $what" }
    if ((Get-Date) -lt $CreditDay) { & $ok "date: the real command refuses before 07/01/2027 (today $((Get-Date).ToString('dd/MM/yyyy'))); -DryRun goes on" }
    else { & $ok 'date: on or after 07/01/2027, the real command starts' }
    if (-not (Test-Path -LiteralPath $keyFile)) { throw "No API key file at the path waa.ps1 reads (-KeyFile)." }
    $key = (Get-Content -Raw -LiteralPath $keyFile).Trim()
    if ($key.Length -lt 40 -or -not $key.StartsWith('sk-ant-')) { throw 'The API key file does not hold an Anthropic key.' }
    Remove-Variable key
    & $ok "key: present, not shown, valid until $($KeyExpires.ToString('dd/MM/yyyy')) ($([int]($KeyExpires - (Get-Date)).TotalDays) days left)"
    $content = (Invoke-WebRequest -UseBasicParsing "https://github.com/pironjulien/NexusWindows/releases/download/v$version/SHA256SUMS.txt").Content
    $sums = if ($content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($content) } else { [string]$content }
    $line = [string](($sums -split "`n" | Where-Object { $_ -match 'NexusWindows-win-x64\.zip' } | Select-Object -First 1) -replace '\s+.*', '')
    if ($line.Trim() -ne $sha) { throw "waa.ps1 pins $version with SHA-256 $sha; the release says $line." }
    & $ok "pinned release: NexusWindows $version, SHA-256 matches the release's SHA256SUMS.txt"
    & $ok ("plan: " + (($plan | ForEach-Object { "$($_.Name) $($_.Cap) `$" }) -join ' -> ') + " = $total `$")
    # The same chain, each run replaced by one recorded task replayed (no model): rehearsal from r19, strict from
    # full-strict, normal from full-normal; the control run with a key the API refuses (its preparation only).
    $sources = @{ 'r20' = @('results\r19-3.20.13-normal', 'notepad/a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS');
                  'jan-full-strict' = @('results\full-strict', 'notepad/366de66e-cbae-4d72-b042-26390db2b145-WOS');
                  'jan-full-normal' = @('results\full-normal-3.20.13', 'notepad/366de66e-cbae-4d72-b042-26390db2b145-WOS,chrome/06fe7178-4491-4589-810f-2e2bc9502122-wos');
                  'jan-full-control' = @('control', 'chrome/06fe7178-4491-4589-810f-2e2bc9502122-wos') }
    # The control run with a key the API refuses: its preparation (the same patched setup) runs, its model call fails
    # and costs nothing; the check is its declared preparation and its Chrome task prepared, not a score.
    $fakeKey = Join-Path ([IO.Path]::GetTempPath()) 'nexus-waa-dry-run-key.txt'
    Set-Content -LiteralPath $fakeKey -Value ('sk-ant-dry-run-refused-by-the-api-' + ('0' * 40)) -NoNewline
    # A Chrome task too: its preparation opens pages through Chrome's debugging port (the profile junction of
    # deploy_vm.py); a preparation that fails leaves no transcript, and the dry run fails (16 Chrome tasks at stake).
    $dry = foreach ($run in $plan) {
        $source = $sources.Keys | Where-Object { $run.Name.StartsWith($_) } | Select-Object -First 1
        if (-not $source) { Write-Host "--  $($run.Name): needs the model, not started (place and cap checked)"; continue }
        $replay, $task = $sources[$source]
        $flags = ($run.Args -replace '-Mode \w+', '').Trim()
        if ($replay -eq 'control') { "dry-$($run.Name)|-Mode tasks -Tasks $task $flags -KeyFile $fakeKey -BudgetUsd $($run.Cap)".Trim(); continue }
        "dry-$($run.Name)|-Mode tasks -Tasks $task -Replay $(Join-Path $PSScriptRoot $replay) $flags -BudgetUsd $($run.Cap)".Trim()
    }
    foreach ($d in $dry) { Remove-Item -Recurse -Force (Join-Path $PSScriptRoot ('results\' + ($d -split '\|')[0])) -ErrorAction SilentlyContinue }
    & (Join-Path $PSScriptRoot 'waa-chain.ps1') -Runs $dry
    foreach ($d in $dry) {
        $name = ($d -split '\|')[0]
        $summary = Join-Path $PSScriptRoot "results\$name\summary.json"
        if (-not (Test-Path $summary)) { throw "$name left no summary." }
        $s = Get-Content -Raw $summary | ConvertFrom-Json
        $control = $d -match ' -Control'
        # A stalled client (restarted by supervise.py after 20 min) is a preparation that hung (Chrome's first start).
        if ($s.supervise.stall) { throw "$name : the client stalled $($s.supervise.stall) time(s) (a task's preparation hung)." }
        if ($control) {
            # Navi with a refused key plays nothing: its Chrome task's preparation is read in the container's log.
            $log = & wsl.exe -d Ubuntu-24.04 -u root -- cat "/root/waa/runs/$name/results/container.log" 2>$null
            if (-not ($log | Select-String -SimpleMatch 'Opened tab 3')) { throw "$name : the control's Chrome task was not prepared (no tabs opened)." }
        } else {
            if ($s.tasks_evaluated -lt $s.tasks_planned) { throw "$name evaluated $($s.tasks_evaluated) of $($s.tasks_planned) tasks." }
            if ((Get-Content -Raw (Join-Path $PSScriptRoot "results\$name\nexuswindows.txt")) -notmatch [regex]::Escape("v$version sha256 $sha")) { throw "$name did not run the pinned release." }
            foreach ($chrome in @(Get-ChildItem -Directory (Join-Path $PSScriptRoot "results\$name\tasks\chrome") -ErrorAction SilentlyContinue)) {
                if (-not (Test-Path (Join-Path $chrome.FullName 'nexus-transcript.jsonl'))) { throw "$name : Chrome task $($chrome.Name) was not prepared (debugging port), it was never played." }
            }
            if ($d -match 'chrome/' -and -not (Test-Path (Join-Path $PSScriptRoot "results\$name\tasks\chrome"))) { throw "$name : the Chrome task left no result (its preparation failed)." }
        }
        # The same declared preparation for every run, control included (read from the setup the run really used).
        if (-not ($s.protocol_deviations | Where-Object { $_ -match 'no-first-run' })) { throw "$name : its summary does not declare Chrome's --no-first-run preparation." }
        if ($control) { & $ok "$name : VM, the arena's Navi agent, Chrome prepared, same declared preparation (no model call)"; continue }
        & $ok "$name : VM, pinned NexusWindows, arena loop and evaluator, results saved ($($s.tasks_evaluated)/$($s.tasks_planned))"
    }
    # The control's dry run evaluates nothing (refused key), so the chain would rightly start it again: resume is
    # checked on the runs that finish.
    $finished = @($dry | Where-Object { $_ -notmatch ' -Control' })
    $again = & (Join-Path $PSScriptRoot 'waa-chain.ps1') -Runs $finished
    if (@($again | Where-Object { $_ -match 'complete, skipped' }).Count -ne $finished.Count) { throw "Resume: the chain did not skip every finished run: $again" }
    & $ok 'resume: the same command again skips every finished run'
    foreach ($d in $dry) { Remove-Item -Recurse -Force (Join-Path $PSScriptRoot ('results\' + ($d -split '\|')[0])) -ErrorAction SilentlyContinue }
    Write-Host 'Dry run passed: on 7 January only the command is left to run.'
    return
}

if ((Get-Date) -lt $CreditDay -and -not $Force) { throw 'Not before 7 January 2027 (the API credit is renewed that day).' }
& (Join-Path $PSScriptRoot 'waa-chain.ps1') -Start -Runs ($plan | ForEach-Object { "$($_.Name)|$($_.Args) -BudgetUsd $($_.Cap)" })
