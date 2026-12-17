# A lab VM of WindowsAgentArena, for engine work without a model (no API call): the arena's golden image, its apps and
# server, NexusWindows and its bridge, and nothing else running. Experiments are Python scripts run in the container
# (lab_call.py: NexusWindows calls through the bridge, the arena server's /setup routes).
#
#   pwsh -NoProfile -File bench\waa-agent\lab.ps1 -Action start -NexusZip <zip>   # fresh copy of the golden image
#   pwsh -NoProfile -File bench\waa-agent\lab.ps1 -Action engine -NexusZip <zip>  # another engine, same VM
#   pwsh -NoProfile -File bench\waa-agent\lab.ps1 -Action run -Script <file.py> [-Arguments ...]
#   pwsh -NoProfile -File bench\waa-agent\lab.ps1 -Action stop                   # VM shut down, its disk freed
#
# Same container name as the runs (winarena-nexus is left alone): one VM at a time, so a lab refuses to start while a
# run's container is up. Half of this PC's logical processors, like waa.ps1.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('start', 'engine', 'run', 'stop')][string]$Action,
    [string]$NexusZip = '',
    [string]$Script = '',
    [string[]]$Arguments = @()
)
$ErrorActionPreference = 'Stop'
$Distro = 'Ubuntu-24.04'
$Root = '/root/waa'
$Image = 'windowsarena/winarena:latest'
$Here = $PSScriptRoot

function Invoke-Wsl([string]$Text) {
    $env:WSL_UTF8 = '1'
    $encoded = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes(($Text -replace "`r", '')))
    & wsl.exe -d $Distro -u root -- bash -c "echo $encoded | base64 -d | bash -euo pipefail"
    if ($LASTEXITCODE) { throw "WSL step failed (exit $LASTEXITCODE)." }
}
function Get-WslPath([string]$WindowsPath) {
    $full = [IO.Path]::GetFullPath($WindowsPath)
    '/mnt/' + $full.Substring(0, 1).ToLowerInvariant() + ($full.Substring(2) -replace '\\', '/')
}
function Copy-LabFiles {
    if (-not $NexusZip -or -not (Test-Path -LiteralPath $NexusZip)) { throw '-NexusZip: a NexusWindows package (commun/package.ps1 or a release zip).' }
    $a = Get-WslPath $Here; $z = Get-WslPath $NexusZip
    Invoke-Wsl @"
mkdir -p $Root/lab/vm
cp '$z' $Root/lab/nw.zip
cp $a/deploy_vm.py $a/lab_call.py $Root/lab/ && cp $a/vm/nwbridge.py $Root/lab/vm/
sed -i 's/\r$//' $Root/lab/*.py $Root/lab/vm/*.py
test -f $Root/nexus/compare.zip && cp $Root/nexus/compare.zip $Root/lab/ || true
"@
}
$deploy = 'python /lab/deploy_vm.py --zip /lab/nw.zip --bridge /lab/vm/nwbridge.py --compare /lab/compare.zip'

switch ($Action) {
    'start' {
        Copy-LabFiles
        $cpus = [Math]::Max(2, [Math]::Floor([Environment]::ProcessorCount / 2))
        $client = "$Root/WindowsAgentArena/src/win-arena-container/client"
        Invoke-Wsl @"
if docker ps --format '{{.Names}}' | grep -qx winarena-nexus; then echo 'A run (winarena-nexus) is up: one VM at a time'; exit 6; fi
docker rm -f winarena-lab >/dev/null 2>&1 || true
rm -rf $Root/runs/lab && mkdir -p $Root/runs/lab
cp -a --sparse=always $Root/golden $Root/runs/lab/storage
docker run -d --name winarena-lab --platform linux/amd64 --device=/dev/kvm -e RAM_SIZE=8G -e CPU_CORES=8 --cpus $cpus \
  -p 127.0.0.1:8006:8006 -v $Root/runs/lab/storage/.:/storage -v $Root/WindowsAgentArena/src/win-arena-container/vm/setup/.:/shared \
  -v $client/.:/client -v $Root/lab/.:/lab --cap-add NET_ADMIN --stop-timeout 120 --entrypoint /bin/bash $Image \
  -c 'cd / && ./entry_setup.sh && $deploy && echo LAB-READY && sleep infinity' >/dev/null
for i in `$(seq 1 180); do docker logs winarena-lab 2>&1 | grep -q LAB-READY && break; sleep 10; done
docker logs winarena-lab 2>&1 | grep -E 'LAB-READY|bridge|engine|Error' | tail -5
"@
        # WSL shuts an idle distro down (with the lab's container) a few minutes after its last wsl.exe ends: a hidden
        # wsl.exe waits on the container for as long as it runs (measured 17/12/2026: the lab died 5 min after start).
        Start-Process -WindowStyle Hidden -FilePath wsl.exe -ArgumentList '-d', $Distro, '-u', 'root', '--', 'docker', 'wait', 'winarena-lab' | Out-Null
    }
    'engine' { Copy-LabFiles; Invoke-Wsl "docker exec winarena-lab $deploy | tail -3" }
    'run' {
        if (-not $Script) { throw '-Script: a Python file run in the lab container.' }
        $s = Get-WslPath $Script
        $quoted = ($Arguments | ForEach-Object { "'" + ($_ -replace "'", "'\''") + "'" }) -join ' '
        Invoke-Wsl "cp '$s' $Root/lab/exp.py && sed -i 's/\r$//' $Root/lab/exp.py && docker exec -w /lab winarena-lab python /lab/exp.py $quoted"
    }
    'stop' {
        Invoke-Wsl @"
if docker ps -a --format '{{.Names}}' | grep -qx winarena-lab; then
  docker exec winarena-lab bash -c "curl -s -m 20 -X POST http://20.20.20.21:5000/setup/execute -H 'Content-Type: application/json' -d '{\"command\": \"shutdown /s /f /t 0\", \"shell\": true}'" >/dev/null 2>&1 || true
  sleep 30; docker stop winarena-lab >/dev/null 2>&1 || true; docker rm winarena-lab >/dev/null 2>&1 || true
fi
rm -rf $Root/runs/lab; fstrim / 2>/dev/null || true; echo 'lab stopped, disk freed'
"@
    }
}
