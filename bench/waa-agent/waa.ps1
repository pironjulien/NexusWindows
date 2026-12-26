# WindowsAgentArena with the Claude + NexusWindows agent: one command, from the golden image to the summary.
#
#   pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode prepare      # once: builds the arena's Windows 11 golden image
#   pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode rehearsal -KeyFile <file>    # the 12 rehearsal tasks (rehearsal.json)
#   pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode full -KeyFile <file>         # the 154 tasks of test_all.json
#   pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode tasks -Tasks 'notepad/a7d4...-WOS' -KeyFile <file>
#
# Same run name (-Run) again = resume: the arena client skips tasks that have a result.txt, the ledger keeps the
# spending of the earlier part; the VM starts again from a fresh copy of the golden image (each run's disk is freed
# once its results are saved).
#
# Exit code (read by waa-chain.ps1): 0 the run ended normally; 2 it stopped at its spending cap; 3 it stopped on request
# (the stop file, -StopFile, touched after it started: checked between tasks); 4 the API refused the key or the
# account (401, 402, 403, no credit left: nexus_claude/run_stop.py); 1 anything else (container error, docker stop...).
#
# Environment: the official arena container (windowsarena/winarena, QEMU/KVM) in Docker inside WSL 2 (distro
# Ubuntu-24.04), never the user's own Windows. The VM gets the arena's defaults (8 GB, 8 cores); the container is
# capped to half of this PC's logical processors. Each run starts from a copy of the golden image, so tasks never
# inherit a former run's state. The API key is read from the file given by -KeyFile and handed to the container through
# the environment (WSLENV), never written to disk or to a command line.
[CmdletBinding()]
param(
    [ValidateSet('prepare', 'rehearsal', 'full', 'tasks')][string]$Mode = 'full',
    [string]$Model = 'claude-opus-5-6',
    [ValidateSet('low', 'medium', 'high', 'xhigh', 'max')][string]$Effort = 'medium',
    [int]$MaxSteps = 15,
    # Hard cap for this run's ledger (resumes included). The full run's default leaves room for a second pass.
    [double]$BudgetUsd = 0,
    [string]$Run = '',
    [string[]]$Tasks = @(),
    # The file that holds the Anthropic API key, needed by every run that calls the model (not by prepare nor -Replay).
    [string]$KeyFile = '',
    # A NexusWindows package built locally (commun/package.ps1), to rehearse an engine change before its release; its
    # SHA-256 is printed and kept in the run's results. Without it, the pinned release below is downloaded and checked.
    [string]$NexusZip = '',
    # Strict background mode: the agent never uses the real mouse, keyboard or foreground (enforced by the harness).
    # Without it, NexusWindows as shipped: background first, foreground=true only when no background route exists.
    [switch]$Strict,
    # Control run: the arena's own reference agent (Navi: screenshots, Set-of-Marks, pyautogui = the VM's real mouse
    # and keyboard) with the same model and effort, without NexusWindows: what NexusWindows adds, on the same tasks.
    [switch]$Control,
    # Replay without a model: the NexusWindows calls recorded in that run's results folder (tasks\<domain>\<id>\
    # nexus-transcript.jsonl) are sent again to the engine under test (-NexusZip), in the arena's loop and with its
    # evaluator: what an engine change wins or loses on the very gestures of a real run, for no API credit.
    [string]$Replay = '',
    # Touched (waa-chain.ps1 -Stop) after this run started: the run ends before its next task, summary written.
    [string]$StopFile = (Join-Path $HOME '.nexus\waa\chain.stop'),
    # A stop file touched after this time (seconds since the epoch) stops the run; by default this run's start.
    # waa-chain.ps1 gives its own start: a stop asked while this run was still being prepared is not missed.
    [long]$StopAfter = 0
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($Control -and $Strict) { throw '-Control runs the arena''s own agent: -Strict does not apply to it.' }
if ($Replay -and $Control) { throw '-Replay replays nexus-claude runs only.' }
if ($Replay -and -not (Test-Path -LiteralPath (Join-Path $Replay 'tasks'))) { throw "-Replay: no tasks folder in $Replay." }
if ($Mode -ne 'prepare' -and -not $Replay -and -not $KeyFile) { throw '-KeyFile: give the file that holds the Anthropic API key.' }

# Pinned inputs: the arena's code and the NexusWindows release measured.
$Distro = 'Ubuntu-24.04'
$WaaRepo = 'https://github.com/microsoft/WindowsAgentArena'
$WaaCommit = 'eb220c4dcf64babefc1bfc287edda91ab04132ed'
$NexusVersion = '3.23.8'
$NexusSha256 = '99475ca9c8720fbecf84898a35b567b3d8ef9aaff20ee47f76a4c55164b264da'
$IsoUrl = 'https://go.microsoft.com/fwlink/?LinkId=2382600&clcid=0x409&culture=en-us&country=us'
$Root = '/root/waa'                      # in the WSL distro (ext4: fast bind mounts for the 30 GB disk)
$Here = $PSScriptRoot
$Image = 'windowsarena/winarena:latest'

if ($BudgetUsd -le 0) { $BudgetUsd = @{ prepare = 0; rehearsal = 15; full = 95; tasks = 5 }[$Mode] }
if (-not $Run) { $Run = "$((Get-Date).ToString('yyyy-MM-dd'))-$Mode-$(if ($Control) { 'control' } elseif ($Strict) { 'strict' } else { 'normal' })-$Model-$Effort" }
if ($Run -notmatch '^[A-Za-z0-9._-]+$') { throw "Run name '$Run': letters, digits, dot, dash and underscore only." }

function Invoke-Wsl([string]$Script, [switch]$Quiet) {
    $env:WSL_UTF8 = '1'
    # LF only: bash must not see the CR of a Windows here-string.
    $bytes = [Text.Encoding]::UTF8.GetBytes(($Script -replace "`r", ''))
    $encoded = [Convert]::ToBase64String($bytes)
    # Streamed line by line (a run's log follows for hours), and returned.
    $out = & wsl.exe -d $Distro -u root -- bash -c "echo $encoded | base64 -d | bash -euo pipefail" |
        ForEach-Object { if (-not $Quiet) { Write-Host $_ }; $_ }
    $code = $LASTEXITCODE
    if ($code) { throw "WSL step failed (exit $code)." }
    $out
}

function Get-WslPath([string]$WindowsPath) {
    $full = [IO.Path]::GetFullPath($WindowsPath)
    '/mnt/' + $full.Substring(0, 1).ToLowerInvariant() + ($full.Substring(2) -replace '\\', '/')
}

# 1. WSL distro, Docker and KVM.
$distros = (& wsl.exe -l -q) -replace "`0", '' | Where-Object { $_.Trim() }
if ($distros -notcontains $Distro) {
    Write-Host "Installing WSL distro $Distro"
    & wsl.exe --install -d $Distro --no-launch
    if ($LASTEXITCODE) { throw "wsl --install failed ($LASTEXITCODE)" }
}
Invoke-Wsl @'
if ! command -v docker >/dev/null; then
  export DEBIAN_FRONTEND=noninteractive
  apt-get update -qq && apt-get install -y -qq docker.io git jq >/dev/null
fi
if ! docker info >/dev/null 2>&1; then
  (systemctl start docker 2>/dev/null || service docker start) >/dev/null
  for i in $(seq 30); do docker info >/dev/null 2>&1 && break; sleep 1; done
fi
docker info >/dev/null
test -e /dev/kvm || { echo "No /dev/kvm in WSL: nested virtualization is off"; exit 3; }
'@ | Out-Null

# 2. The arena's code at the pinned commit, its image, and the agent files.
Invoke-Wsl @"
mkdir -p $Root
if [ ! -d $Root/WindowsAgentArena/.git ]; then git clone --quiet $WaaRepo $Root/WindowsAgentArena; fi
cd $Root/WindowsAgentArena
if [ "`$(git rev-parse HEAD)" != "$WaaCommit" ]; then git fetch --quiet origin && git checkout --quiet --force $WaaCommit; fi
git checkout --quiet -- src/win-arena-container/client/run.py src/win-arena-container/client/desktop_env/controllers/setup.py
docker image inspect $Image >/dev/null 2>&1 || docker pull $Image
"@ | Out-Null

$stage = Join-Path ([IO.Path]::GetTempPath()) "nexus-waa-$PID"
New-Item -ItemType Directory -Force $stage | Out-Null
try {
    $zip = Join-Path $stage 'NexusWindows-win-x64.zip'
    if ($NexusZip) { Copy-Item -LiteralPath $NexusZip $zip }
    else { Invoke-WebRequest -Uri "https://github.com/pironjulien/NexusWindows/releases/download/v$NexusVersion/NexusWindows-win-x64.zip" -OutFile $zip }
    $file = [IO.File]::OpenRead($zip)
    try { $sha = ([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($file)) -replace '-').ToLowerInvariant() } finally { $file.Dispose() }
    if (-not $NexusZip -and $sha -ne $NexusSha256) { throw "NexusWindows $NexusVersion zip: SHA-256 $sha, expected $NexusSha256." }
    Write-Host ("NexusWindows package: {0} (SHA-256 {1})" -f ($(if ($NexusZip) { "local $NexusZip" } else { "release v$NexusVersion" }), $sha))
    Set-Content -Encoding utf8NoBOM (Join-Path $stage 'nexuswindows.txt') ("{0} sha256 {1}" -f ($(if ($NexusZip) { 'local package' } else { "v$NexusVersion" }), $sha))

    # The scripted bench's observer (bench/Compare), published like bench/run.ps1 does, for the 3 axes in the VM.
    if ($Mode -ne 'prepare') {
        $compare = Join-Path $stage 'compare'
        & dotnet publish (Join-Path (Split-Path -Parent $Here) 'Compare\Compare.csproj') -c Release -r win-x64 --self-contained -o $compare -p:DebugType=none --nologo -v quiet
        if ($LASTEXITCODE) { throw 'dotnet publish of bench/Compare failed.' }
        Compress-Archive -Path (Join-Path $compare '*') -DestinationPath (Join-Path $stage 'compare.zip')
    }

    $client = "$Root/WindowsAgentArena/src/win-arena-container/client"
    $tasksName = ''
    if ($Mode -ne 'prepare') {
        # The task list handed to the arena's run.py (its own format: domain -> ids).
        $selection = switch ($Mode) {
            'full' { $null }
            'rehearsal' {
                $r = Get-Content -Raw (Join-Path $Here 'rehearsal.json') | ConvertFrom-Json -AsHashtable
                $o = [ordered]@{}; foreach ($k in ($r.Keys | Sort-Object)) { if (-not $k.StartsWith('_')) { $o[$k] = @($r[$k]) } }; $o
            }
            'tasks' {
                if (-not $Tasks) { throw '-Mode tasks needs -Tasks domain/id[,domain/id...]' }
                $o = [ordered]@{}
                foreach ($t in ($Tasks -split ',' | Where-Object { $_ })) { $d, $i = $t -split '/', 2; if (-not $o.Contains($d)) { $o[$d] = @() }; $o[$d] += $i }; $o
            }
        }
        if ($selection) {
            $tasksName = "evaluation_examples_windows/nexus_$Run.json"
            $selection | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8NoBOM (Join-Path $stage 'tasks.json')
        } else { $tasksName = 'evaluation_examples_windows/test_all.json' }
    }

    $agentSrc = Get-WslPath $Here
    $stageWsl = Get-WslPath $stage
    Invoke-Wsl @"
rm -rf $Root/nexus && mkdir -p $Root/nexus/vm
cp $agentSrc/deploy_vm.py $agentSrc/container_run.sh $agentSrc/summarize.py $agentSrc/supervise.py $agentSrc/rehearsal.json $agentSrc/requirements.txt $Root/nexus/
cp $agentSrc/vm/nwbridge.py $Root/nexus/vm/
cp $stageWsl/NexusWindows-win-x64.zip $stageWsl/nexuswindows.txt $Root/nexus/
if [ -f $stageWsl/compare.zip ]; then cp $stageWsl/compare.zip $Root/nexus/; fi
sed -i 's/\r$//' $Root/nexus/*.sh $Root/nexus/*.py $Root/nexus/vm/*.py
rm -rf $client/mm_agents/nexus_claude && cp -r $agentSrc/nexus_claude $client/mm_agents/
rm -rf $Root/nexus/replay
$(if ($Replay) { "mkdir -p $Root/nexus/replay && cp -r '$(Get-WslPath $Replay)/tasks' $Root/nexus/replay/" })
python3 $agentSrc/patch_run.py $client/run.py
python3 $agentSrc/patch_run.py $client/desktop_env/controllers/setup.py
if [ -f $stageWsl/tasks.json ]; then cp $stageWsl/tasks.json $client/$tasksName; fi
"@ | Out-Null
} finally {
    Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
}

$cores = [Environment]::ProcessorCount
$cpus = [Math]::Max(2, [Math]::Floor($cores / 2))

# 3. The golden image (once): the arena's own unattended Windows 11 install and app setup, then a clean shutdown.
if ($Mode -eq 'prepare') {
    Invoke-Wsl @"
golden=$Root/golden
if [ -f `$golden/windows.boot ]; then echo "Golden image already there: `$golden"; exit 0; fi
mkdir -p `$golden && rm -rf `$golden/*   # an unfinished install is started over
# The arena asks for Microsoft's Windows 11 Enterprise Evaluation ISO, English (United States), renamed setup.iso.
# Its image has no downloader: fetched here from Microsoft's Evaluation Center link (redirects to
# software-static.download.prss.microsoft.com, ...CLIENTENTERPRISEEVAL_OEMRET_x64FRE_en-us.iso).
if [ ! -s $Root/setup.iso ]; then
  echo "Downloading the Windows 11 Enterprise Evaluation ISO (en-US) from Microsoft"
  curl -fL --retry 5 -o $Root/setup.iso.part '$IsoUrl'
  mv $Root/setup.iso.part $Root/setup.iso
fi
iso="--mount type=bind,source=$Root/setup.iso,target=/custom.iso"
# The image's app list (/oem/tools_config.json) points at LibreOffice 24.8.2 on mirrors that dropped it (404 on all
# three on 16/12/2026; setup.ps1 then skips LibreOffice and 43 tasks lose their app). Same release, from The Document
# Foundation's archive; every other entry is left as the image has it.
mkdir -p $Root/oem-fix
docker run --rm --entrypoint /bin/cat $Image /oem/tools_config.json > $Root/oem-fix/tools_config.json
python3 - $Root/oem-fix/tools_config.json <<'PY'
import json, sys
p = sys.argv[1]
c = json.load(open(p))
c["LibreOffice"]["mirrors"] = ["https://downloadarchive.documentfoundation.org/libreoffice/old/24.8.2.1/win/x86_64/LibreOffice_24.8.2.1_Win_x86-64.msi"] + c["LibreOffice"]["mirrors"]
json.dump(c, open(p, "w"), indent=4)
PY
# The arena server imports pywinauto, which pulls the latest pywin32; from 16/12/2026's pywin32, win32ui no longer
# loads on this fresh Windows ("DLL load failed while importing win32ui": its MFC DLL is not there), so the server
# never starts. pywin32 306, the release current when the arena was published, ships that DLL: pinned after the
# image's own requirements (pip downgrades the one pywinauto brought).
docker run --rm --entrypoint /bin/cat $Image /oem/server/requirements.txt > $Root/oem-fix/requirements.txt
printf '\npywin32==306\n' >> $Root/oem-fix/requirements.txt
iso="`$iso -v $Root/oem-fix/tools_config.json:/oem/tools_config.json:ro -v $Root/oem-fix/requirements.txt:/oem/server/requirements.txt:ro"
docker rm -f winarena-nexus-prepare >/dev/null 2>&1 || true
docker run -d --name winarena-nexus-prepare --platform linux/amd64 --device=/dev/kvm \
  -e RAM_SIZE=8G -e CPU_CORES=8 --cpus $cpus -p 127.0.0.1:8006:8006 `$iso \
  -v `$golden/.:/storage -v $Root/WindowsAgentArena/src/win-arena-container/vm/setup/.:/shared \
  -v $client/.:/client --cap-add NET_ADMIN --stop-timeout 120 --entrypoint /bin/bash \
  $Image -c './entry.sh --prepare-image true --start-client false' >/dev/null
# The arena's entry_setup.sh waits for its server forever: a VM that never comes up is stopped after 3 hours.
timeout 3h docker logs -f winarena-nexus-prepare || true
docker rm -f winarena-nexus-prepare >/dev/null
test -f `$golden/windows.boot || { echo "The golden image is not complete (no windows.boot)"; exit 4; }
ls -la `$golden
"@ | Out-Null
    return
}

# 4. A run: its own copy of the golden image, the arena container, the arena client with nexus-claude.
$key = if ($Replay) { 'replay-makes-no-api-call' } else { (Get-Content -Raw -LiteralPath $KeyFile).Trim() }
$env:ANTHROPIC_API_KEY = $key
$env:NEXUS_WAA_BUDGET_USD = "$BudgetUsd"
$env:NEXUS_WAA_EFFORT = $Effort
$env:NEXUS_WAA_STRICT = $(if ($Strict) { '1' } else { '0' })
$env:NEXUS_WAA_AGENT = $(if ($Control) { 'navi-claude' } elseif ($Replay) { 'nexus-replay' } else { 'nexus-claude' })
$env:NEXUS_WAA_REPLAY = '/nexus/replay'
# The stop file's folder, mounted read-only in the container; a stop file older than this run is a former stop.
$started = Get-Date
$stopDir = Split-Path -Parent ([IO.Path]::GetFullPath($StopFile))
New-Item -ItemType Directory -Force $stopDir | Out-Null
$env:NEXUS_WAA_STOP_FILE = '/control/' + (Split-Path -Leaf $StopFile)
$env:NEXUS_WAA_STOP_AFTER = [string]$(if ($StopAfter -gt 0) { $StopAfter } else { ([DateTimeOffset]$started).ToUnixTimeSeconds() })
$env:WSLENV = 'ANTHROPIC_API_KEY/u:NEXUS_WAA_BUDGET_USD/u:NEXUS_WAA_EFFORT/u:NEXUS_WAA_STRICT/u:NEXUS_WAA_AGENT/u:NEXUS_WAA_REPLAY/u:NEXUS_WAA_STOP_FILE/u:NEXUS_WAA_STOP_AFTER/u'
Write-Host "Run $Run : $Mode, $(if ($Control) { 'control (the arena''s Navi agent, no NexusWindows)' } elseif ($Strict) { 'strict background' } else { 'normal (background first)' }), $Model, effort $Effort, $MaxSteps steps, cap $BudgetUsd `$, container on $cpus of $cores logical processors"
$containerExit = -1
try {
    $runOutput = Invoke-Wsl @"
golden=$Root/golden
test -f `$golden/windows.boot || { echo "No golden image: run waa.ps1 -Mode prepare first"; exit 5; }
run=$Root/runs/$Run
mkdir -p `$run/results
# A resumed run starts with no stop reason and no summary of its earlier part: a part that fails before its summary
# must not be read as the earlier part's end (a stale « budget » would let the chain go on).
rm -f `$run/results/run-stop.json `$run/results/summary.json `$run/results/summary.md
name=winarena-nexus
# One VM at a time: a run (or a dry run, or the lab) already up is never removed by another one.
for other in `$name winarena-lab winarena-nexus-prepare; do
  if docker ps --format '{{.Names}}' | grep -qx `$other; then echo "A VM is already up (`$other): one run at a time, nothing started"; exit 6; fi
done
docker rm -f `$name >/dev/null 2>&1 || true
# Always a fresh copy: a run cut short (power, reboot, WSL stopped) leaves a dirty or half-copied disk behind, on which
# Windows would start in Automatic Repair, or with an earlier task's state.
echo "Copying the golden image for this run"
rm -rf `$run/storage && cp -a --sparse=always `$golden `$run/storage
docker run -d --name `$name --platform linux/amd64 --device=/dev/kvm \
  -e RAM_SIZE=8G -e CPU_CORES=8 --cpus $cpus -p 127.0.0.1:8006:8006 \
  -e ANTHROPIC_API_KEY -e NEXUS_WAA_BUDGET_USD -e NEXUS_WAA_EFFORT -e NEXUS_WAA_STRICT -e NEXUS_WAA_AGENT -e NEXUS_WAA_REPLAY \
  -e NEXUS_WAA_STOP_FILE -e NEXUS_WAA_STOP_AFTER -v '$(Get-WslPath $stopDir)':/control:ro \
  -v `$run/storage/.:/storage -v $Root/WindowsAgentArena/src/win-arena-container/vm/setup/.:/shared \
  -v $client/.:/client -v $Root/nexus/.:/nexus -v `$run/results/.:/results \
  --cap-add NET_ADMIN --stop-timeout 120 --entrypoint /bin/bash \
  $Image -c 'bash /nexus/container_run.sh $tasksName $Model $MaxSteps /results' >/dev/null
docker logs -f `$name 2>&1 | grep --line-buffered -E '\[nexus\]|Result:|TESTING ON TASK|Exception|Error|Budget|Average score|Evaluated|Cost|VM is up|NexusWindows|bridge|Traceback'
code=`$(docker wait `$name)
docker logs `$name > `$run/results/container.log 2>&1 || true
docker stop `$name >/dev/null 2>&1 || true
docker rm `$name >/dev/null 2>&1 || true
echo "container exit `$code"
"@
    $containerExit = [int](($runOutput | Select-String 'container exit (\d+)' | Select-Object -Last 1).Matches.Groups[1].Value)
} finally {
    Remove-Item Env:\ANTHROPIC_API_KEY -ErrorAction SilentlyContinue
}

# 5. Results into this repository (no image, no key): summary, ledger, per-task results and transcripts.
$dest = Join-Path $Here "results\$Run"
New-Item -ItemType Directory -Force $dest | Out-Null
$destWsl = Get-WslPath $dest
Invoke-Wsl @"
cd $Root/runs/$Run/results
for f in summary.json summary.md cost-ledger.jsonl supervise.jsonl; do [ -f `$f ] && cp -f `$f $destWsl/; done
cp -f $Root/nexus/nexuswindows.txt $destWsl/ 2>/dev/null || true
find . -name result.txt -o -name nexus-transcript.jsonl | while read f; do mkdir -p "$destWsl/tasks/`$(dirname "`$f" | sed 's#^\./pyautogui/[^/]*/[^/]*/0/##')"; cp "`$f" "$destWsl/tasks/`$(dirname "`$f" | sed 's#^\./pyautogui/[^/]*/[^/]*/0/##')/"; done
# The run's VM disk (a 30 GB copy of the golden image) is never read again once the run is over: freed, and the freed
# blocks handed back to Windows (WSL sparse disk), so runs do not pile up on C: (456 GB after 21 runs, 16/12/2026).
rm -rf $Root/runs/$Run/storage
fstrim / 2>/dev/null || true
"@ -Quiet | Out-Null
# Pages read in the VM can show where this PC is (it is the VM's way to the Internet): masked before anything is committed.
& (Join-Path $Here 'scrub_results.ps1') -Folder $dest
$elapsed = (Get-Date) - $started
Write-Host ("Run {0} took {1:hh\:mm\:ss}. Results: {2}" -f $Run, $elapsed, $dest)
if (Test-Path (Join-Path $dest 'summary.md')) { Get-Content (Join-Path $dest 'summary.md') | Select-Object -First 5 | ForEach-Object { Write-Host $_ } }
if ($containerExit -eq 0) { exit 0 }
# Why it stopped early, from this run's own summary (summarize.py reads run-stop.json; a summary older than this run
# is an earlier part's).
$summaryFile = Join-Path $dest 'summary.json'
$stopped = if ((Test-Path $summaryFile) -and (Get-Item $summaryFile).LastWriteTime -ge $started) { (Get-Content -Raw $summaryFile | ConvertFrom-Json).stopped } else { $null }
$reason = if ($stopped) { [string]$stopped.reason } else { '' }
switch ($reason) {
    'budget' { Write-Host "Run $Run stopped at its spending cap: $($stopped.message)"; exit 2 }
    'stop' { Write-Host "Run $Run stopped on request (stop file $StopFile)."; exit 3 }
    'api' { Write-Host "Run $Run stopped: $($stopped.message)"; exit 4 }
}
Write-Host "The arena container ended with exit $containerExit (log: $Root/runs/$Run/results/container.log in WSL)."
exit 1
