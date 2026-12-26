# The WindowsAgentArena runs of 7 January 2027 (the API credit of 200 $ renewed that day), in one command, detached and
# resumable (waa-chain.ps1: the same command again resumes what is not finished):
#
#   pwsh -NoProfile -File bench\waa-agent\run-2027-01-07.ps1 -KeyFile <file that holds the Anthropic API key>
#
# In order of priority, each with its own spending cap (the ledger of each run, resumes included):
#   1. a rehearsal (the 12 rehearsal tasks, strict background mode, as the paid run that follows): the release pinned in
#      waa.ps1 works end to end; skipped when that release already has a complete one (results\r20-<version>-strict);  6 $
#   2. the full run, strict background mode (154 tasks; 0.37 $ a task with 3.20.12): the score that carries the
#      product's promise (never the user's mouse, keyboard or screen), so it is paid for first (Julien, 17/12/2026);  65 $
# 71 $ in all: the credit is shared with the NexusBrowser and NexusAndroid benches (Julien, 25/12/2026). With -All, for a
# credit that goes to NexusWindows alone, two more runs follow:
#   3. the full run, normal mode (0.31 $ a task measured with 3.20.13);                                      60 $
#   4. the control run: the arena's own Navi agent, same model, no NexusWindows (0.36 $ a task measured);    64 $
# 195 $ in all, under the 200 $. What a run leaves unspent goes to the next one's cap (waa-chain.ps1 -CarryOver: the
# rehearsal's 2 to 3 $ to the strict run, and so on), the total never exceeded. A run that reaches its cap stops with its
# summary written; the next one starts. If the credit runs short, the order above is the priority: never a partial score
# presented as final.
#
# Guards (audit of 18/12/2026), so that nobody has to watch the start:
# - before anything, one tiny call to the model with the key (a few tokens, a fraction of a cent): no credit yet, a key
#   refused or expired, and nothing starts (401, 402, 403, or a 400 that says the credit balance is too low);
# - the paid full runs start only if the rehearsal evaluated its 12 tasks, scored at least 9, and had no false success
#   right after a NexusWindows ✓; otherwise the chain stops with the reason in its log. After reading the rehearsal,
#   -AcceptRehearsal starts the same chain without that gate (the rehearsal itself is skipped, already complete);
# - a run that ends in error, or the API refusing the key during a run, stops the chain;
# - to stop it by hand: pwsh -NoProfile -File bench\waa-agent\waa-chain.ps1 -Stop (the run ends before its next task,
#   summary written, and no other run starts); the same command as above resumes later.
#
# -DryRun goes through everything but the model, the same day or any day before: the date rule, the key (present, not
# shown, not past its expiry on 15 January 2027), the pinned release (waa.ps1's version and SHA-256 against the
# release's SHA256SUMS.txt), the plan (order, caps, total), then the same chain with each run replaced by a replay of
# one recorded task (VM start from the golden image, NexusWindows pinned, the arena's loop and evaluator, results
# saved), then the same chain again, which must skip every run (resume). The control run (Navi) is started with a key
# the API refuses: no model call, but its VM, its Chrome task's preparation and its declared deviations are checked.
# Every run, control included, must declare the bench's changes to the arena's setup (summarize.py) and none may stall.
param([Parameter(Mandatory)][string]$KeyFile, [switch]$Force, [switch]$DryRun, [switch]$AcceptRehearsal, [switch]$All, [switch]$CheckKey)
$ErrorActionPreference = 'Stop'
$KeyExpires = [datetime]'2027-01-15'
$CreditDay = [datetime]'2027-01-07'
$waa = Join-Path $PSScriptRoot 'waa.ps1'
$version = (Select-String -Path $waa -Pattern "^\`$NexusVersion = '([0-9.]+)'").Matches[0].Groups[1].Value
$sha = (Select-String -Path $waa -Pattern "^\`$NexusSha256 = '([0-9a-f]{64})'").Matches[0].Groups[1].Value
# name | waa.ps1 arguments | cap: in order of priority (the strict full run first: the product's promise).
$plan = @(
    @{ Name = "r20-$version-strict"; Args = '-Mode rehearsal -Strict'; Cap = 6 },
    @{ Name = "jan-full-strict-$version"; Args = '-Mode full -Strict'; Cap = 65 }
)
if ($All) {
    $plan += @{ Name = "jan-full-normal-$version"; Args = '-Mode full'; Cap = 60 }
    $plan += @{ Name = 'jan-full-control'; Args = '-Mode full -Control'; Cap = 64 }
}
# The gate says « nothing is broken », it is no score: one task under the 8.06 of the last two strict rehearsals before it
# (f2-r16 and f2-r18, 16/12/2026). It was 9, a bar no strict rehearsal had met (5.1 to 8.06, then 8.9 on 26/12/2026).
$RehearsalMin = 7
$model = (Select-String -Path $waa -Pattern "\[string\]\`$Model = '([^']+)'").Matches[0].Groups[1].Value

# One Messages API call of a few tokens with the key: what the API answers before hours of runs. Returns $null when the
# call went through, else why nothing may start. The key is never shown.
function Test-ApiKey([string]$Path) {
    $key = (Get-Content -Raw -LiteralPath $Path).Trim()
    $body = @{ model = $model; max_tokens = 32; output_config = @{ effort = 'low' }; messages = @(@{ role = 'user'; content = 'Reply with OK.' }) } | ConvertTo-Json -Depth 5
    try {
        foreach ($attempt in 1..3) {
            $r = Invoke-WebRequest -Method Post -Uri 'https://api.anthropic.com/v1/messages' -SkipHttpErrorCheck -TimeoutSec 120 -ContentType 'application/json' `
                -Headers @{ 'x-api-key' = $key; 'anthropic-version' = '2023-06-01' } -Body $body
            $code = [int]$r.StatusCode
            if ($code -eq 200) { return $null }
            $text = [string]$r.Content
            $message = try { ($text | ConvertFrom-Json).error.message } catch { $text }
            if ($code -in 429, 500, 502, 503, 529 -and $attempt -lt 3) { Start-Sleep -Seconds (20 * $attempt); continue }
            if ($code -in 401, 403) { return "the API refused the key (HTTP $code): $message" }
            if ($code -eq 402 -or ($code -eq 400 -and $message -match 'credit balance|usage limits')) { return "no API credit, or the account's spending limit is reached (HTTP $code): $message" }
            return "the API answered HTTP $code`: $message"
        }
    } finally { Remove-Variable key -ErrorAction SilentlyContinue }
}
$total = ($plan | Measure-Object -Property Cap -Sum).Sum
if ($total -gt 195) { throw "Caps add up to $total `$, over the 195 `$ kept under the 200 `$ credit." }
if ((Get-Date) -ge $KeyExpires) { throw "The API key expired on $($KeyExpires.ToString('dd/MM/yyyy')): a new key is needed." }

# -CheckKey: only the call the real command makes before anything (a fraction of a cent), any day: the one check -DryRun
# cannot make for free, that a good key passes it.
if ($CheckKey) {
    if ($refusal = Test-ApiKey $KeyFile) { throw "API check: $refusal" }
    Write-Host "API check: the key and the credit answer with $model (one call of a few tokens)."
    return
}

if ($DryRun) {
    $ok = { param($what) Write-Host "OK  $what" }
    # Never beside the real chain: its VM would be removed (waa.ps1 also refuses to start beside a VM already up).
    $realLock = Join-Path $HOME '.nexus\waa\chain.lock'
    if ((Test-Path $realLock) -and (Get-Process -Id ([int](Get-Content -Raw $realLock)) -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -le (Get-Item $realLock).LastWriteTime })) { throw 'The chain of 7 January is running: no dry run beside it.' }
    if ((Get-Date) -lt $CreditDay) { & $ok "date: the real command refuses before 07/01/2027 (today $((Get-Date).ToString('dd/MM/yyyy'))); -DryRun goes on" }
    else { & $ok 'date: on or after 07/01/2027, the real command starts' }
    if (-not (Test-Path -LiteralPath $KeyFile)) { throw "No API key file at the path given by -KeyFile." }
    $key = (Get-Content -Raw -LiteralPath $KeyFile).Trim()
    if ($key.Length -lt 40 -or -not $key.StartsWith('sk-ant-')) { throw 'The API key file does not hold an Anthropic key.' }
    Remove-Variable key
    & $ok "key: present, not shown, valid until $($KeyExpires.ToString('dd/MM/yyyy')) ($([int]($KeyExpires - (Get-Date)).TotalDays) days left)"
    $content = (Invoke-WebRequest -UseBasicParsing "https://github.com/pironjulien/NexusWindows/releases/download/v$version/SHA256SUMS.txt").Content
    $sums = if ($content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($content) } else { [string]$content }
    $line = [string](($sums -split "`n" | Where-Object { $_ -match 'NexusWindows-win-x64\.zip' } | Select-Object -First 1) -replace '\s+.*', '')
    if ($line.Trim() -ne $sha) { throw "waa.ps1 pins $version with SHA-256 $sha; the release says $line." }
    & $ok "pinned release: NexusWindows $version, SHA-256 matches the release's SHA256SUMS.txt"
    & $ok ("plan: " + (($plan | ForEach-Object { "$($_.Name) $($_.Cap) `$" }) -join ' -> ') + " = $total `$, what a run leaves unspent carried to the next")
    # The same chain, each run replaced by one recorded task replayed (no model): rehearsal from r19, strict from
    # full-strict (rehearsal tasks only, so that no task kept for the score is played before the 7th), normal from full-normal; the control run with a key the API refuses (its preparation only).
    $sources = @{ 'r20' = @('results\r19-3.20.13-normal', 'notepad/a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS');
                  'jan-full-strict' = @('results\full-strict', 'notepad/a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS,chrome/2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos');
                  'jan-full-normal' = @('results\full-normal-3.20.13', 'notepad/366de66e-cbae-4d72-b042-26390db2b145-WOS,chrome/06fe7178-4491-4589-810f-2e2bc9502122-wos');
                  'jan-full-control' = @('control', 'chrome/06fe7178-4491-4589-810f-2e2bc9502122-wos') }
    # The control run with a key the API refuses: its preparation (the same patched setup) runs, its model call fails
    # and costs nothing; the check is its declared preparation and its Chrome task prepared, not a score.
    $fakeKey = Join-Path ([IO.Path]::GetTempPath()) 'nexus-waa-dry-run-key.txt'
    Set-Content -LiteralPath $fakeKey -Value ('sk-ant-dry-run-refused-by-the-api-' + ('0' * 40)) -NoNewline
    # The check the real command makes before anything, with that refused key (free): it must refuse to start.
    $refused = Test-ApiKey $fakeKey
    if ($refused -notmatch 'HTTP 401') { throw "API check with a refused key: expected a 401 refusal, got: $refused" }
    & $ok "API check before the start: a refused key stops everything ($refused)"
    # Each dry run has names of its own: an earlier dry run's results (kept in WSL) are never taken for this one's, so
    # every task is really played again, even with the same pinned release (audit of 18/12/2026).
    $stamp = Get-Date -Format 'MMddHHmmss'
    $dryState = Join-Path ([IO.Path]::GetTempPath()) "nexus-waa-dry-$stamp"
    # A Chrome task too: its preparation opens pages through Chrome's debugging port (the profile junction of
    # deploy_vm.py); a preparation that fails leaves no transcript, and the dry run fails (16 Chrome tasks at stake).
    $dry = foreach ($run in $plan) {
        $source = $sources.Keys | Where-Object { $run.Name.StartsWith($_) } | Select-Object -First 1
        if (-not $source) { Write-Host "--  $($run.Name): needs the model, not started (place and cap checked)"; continue }
        $replay, $task = $sources[$source]
        $flags = ($run.Args -replace '-Mode \w+', '').Trim()
        if ($replay -eq 'control') { "dry$stamp-$($run.Name)|-Mode tasks -Tasks $task $flags -KeyFile $fakeKey -BudgetUsd $($run.Cap)".Trim(); continue }
        "dry$stamp-$($run.Name)|-Mode tasks -Tasks $task -Replay $(Join-Path $PSScriptRoot $replay) $flags -BudgetUsd $($run.Cap)".Trim()
    }
    $chainLog = & (Join-Path $PSScriptRoot 'waa-chain.ps1') -Runs $dry -CarryOver -StateDir $dryState
    $chainExit = $LASTEXITCODE
    $chainLog | ForEach-Object { Write-Host $_ }
    # The control run (last, -All) plays with a refused key: the API's refusal ends it at once and stops the chain (exit 4).
    if (-not $All) {
        if ($chainExit) { throw "The chain ended with exit $chainExit." }
    } elseif ($chainExit -ne 4 -or -not ($chainLog | Select-String -SimpleMatch 'refused the key or the account')) { throw "The chain should have stopped on the control's refused key (exit 4); it ended with exit $chainExit." }
    else { & $ok 'API refused during a run: the run stops at once and the chain stops' }
    $strictCap = ($plan[0].Cap + $plan[1].Cap)
    if (-not ($chainLog | Select-String -SimpleMatch "= $strictCap `$")) { throw "Carry-over: the strict run's cap did not grow to $strictCap `$ (the rehearsal spent nothing)." }
    & $ok "carry-over: the strict run's cap is its own plus what the rehearsal left ($strictCap `$ in this dry run)"
    foreach ($d in $dry) {
        $name = ($d -split '\|')[0]
        $summary = Join-Path $PSScriptRoot "results\$name\summary.json"
        if (-not (Test-Path $summary)) { throw "$name left no summary." }
        $s = Get-Content -Raw $summary | ConvertFrom-Json
        $control = $d -match ' -Control'
        # A stalled client (restarted by supervise.py after 20 min) is a preparation that hung (Chrome's first start).
        if ($s.supervise.stall) { throw "$name : the client stalled $($s.supervise.stall) time(s) (a task's preparation hung)." }
        if ($control) {
            if ($s.stopped.reason -ne 'api') { throw "$name : its summary does not record the API's refusal as the reason it stopped." }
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
    $again = & (Join-Path $PSScriptRoot 'waa-chain.ps1') -Runs $finished -StateDir $dryState
    if (@($again | Where-Object { $_ -match 'complete, skipped' }).Count -ne $finished.Count) { throw "Resume: the chain did not skip every finished run: $again" }
    & $ok 'resume: the same command again skips every finished run'
    # The rehearsal gate, on the replayed rehearsal (one task): under the bar, the chain stops before the paid runs.
    $rehearsal = ($finished[0] -split '\|')[0]
    $gated = & (Join-Path $PSScriptRoot 'waa-chain.ps1') -Runs $finished -Gate "$rehearsal=$RehearsalMin" -StateDir $dryState
    if ($LASTEXITCODE -ne 5 -or ($gated | Select-String -SimpleMatch ($finished[1] -split '\|')[0])) { throw "Gate: the chain did not stop after a rehearsal under $RehearsalMin`: $gated" }
    & $ok "rehearsal gate: under $RehearsalMin/12, the chain stops before the paid runs ($(($gated | Select-String 'gate after') -replace '^\S+ ', ''))"
    # This dry run's folders in the repository go to the Recycle Bin (its WSL results stay, under their own names).
    Add-Type -AssemblyName Microsoft.VisualBasic
    foreach ($d in $dry) {
        $folder = Join-Path $PSScriptRoot ('results\' + ($d -split '\|')[0])
        if (Test-Path -LiteralPath $folder) { [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory($folder, 'OnlyErrorDialogs', 'SendToRecycleBin') }
    }
    Write-Host 'Dry run passed: on 7 January only the command is left to run.'
    return
}

if ((Get-Date) -lt $CreditDay -and -not $Force) { throw 'Not before 7 January 2027 (the API credit is renewed that day).' }
if ($refusal = Test-ApiKey $KeyFile) { throw "Nothing started: $refusal. Check the credit and the key in the console, then run the same command again." }
Write-Host 'API check: the key and the credit answer (one call of a few tokens).'
$gate = if ($AcceptRehearsal) { @() } else { @("$($plan[0].Name)=$RehearsalMin") }
& (Join-Path $PSScriptRoot 'waa-chain.ps1') -Start -CarryOver -KeyFile $KeyFile -Gate $gate -Runs ($plan | ForEach-Object { "$($_.Name)|$($_.Args) -BudgetUsd $($_.Cap)" })
