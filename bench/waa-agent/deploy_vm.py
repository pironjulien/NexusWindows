"""Installs NexusWindows in the WindowsAgentArena VM and starts its TCP bridge, before the first task.

Runs in the arena container (Python 3.9), next to the arena client. Uses only the arena server's own setup endpoints
(/setup/execute, /setup/upload, /setup/launch), the ones the task configs use: the golden image is not modified.
NexusWindows is the published release zip, checked against its SHA-256 by waa.ps1 before it reaches the container.

    python deploy_vm.py --zip /nexus/NexusWindows-win-x64.zip --bridge /nexus/vm/nwbridge.py
"""
import argparse
import socket
import sys
import time

import requests

VM_DIR = r"C:\NexusWaa"


def execute(server, command, timeout=180):
    r = requests.post(server + "/setup/execute", json={"command": command, "shell": True}, timeout=timeout)
    r.raise_for_status()
    return r.json()


def powershell(server, script):
    return execute(server, ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", script])


def upload(server, local, remote):
    with open(local, "rb") as f:
        r = requests.post(server + "/setup/upload", data={"file_path": remote}, files={"file_data": f}, timeout=300)
    r.raise_for_status()


def bridge_up(ip, port, timeout):
    end = time.time() + timeout
    while time.time() < end:
        try:
            with socket.create_connection((ip, port), timeout=3):
                return True
        except OSError:
            time.sleep(2)
    return False


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--zip")
    p.add_argument("--bridge")
    p.add_argument("--no-nexus", action="store_true",
                   help="control run (the arena's own agent): no NexusWindows in the VM, only the bench observer")
    p.add_argument("--ip", default="20.20.20.21")
    p.add_argument("--port", type=int, default=5055)
    p.add_argument("--compare", required=True, help="zip of the published bench/Compare (NexusCompare.exe)")
    p.add_argument("--watch-port", type=int, default=5056)
    a = p.parse_args()
    if not a.no_nexus and not (a.zip and a.bridge):
        p.error("--zip and --bridge are required unless --no-nexus")
    server = "http://%s:5000" % a.ip

    if bridge_up(a.ip, a.port, 1):
        # A bridge from an earlier start of this VM (same golden image session): stop it, redeploy cleanly.
        powershell(server, "Get-CimInstance Win32_Process -Filter \"Name='pythonw.exe'\" | "
                           "Where-Object CommandLine -like '*nwbridge.py*' | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }; "
                           "Get-Process NexusWindows -ErrorAction SilentlyContinue | Stop-Process -Force")
        time.sleep(2)

    # Environment health, before any task. LibreOffice 24.8.2 (the arena's version) carries the MAR online updater:
    # on its first start it now finds a newer release and installs it over itself (measured 16/12/2026: the
    # "LibreOffice Update" window, files locked, the first Calc and Writer tasks without their document, and a
    # different LibreOffice for the rest of the run). Its own policy switches turn both update paths off; the
    # version stays the arena's.
    health = powershell(server, (
        "$ErrorActionPreference='Stop'; "
        "foreach ($k in @('HKLM:\\SOFTWARE\\Policies\\LibreOffice\\org.openoffice.Office.Update\\Update\\Enabled', "
        "'HKLM:\\SOFTWARE\\Policies\\LibreOffice\\org.openoffice.Office.Jobs\\Jobs\\UpdateCheck\\Arguments\\AutoCheckEnabled')) { "
        "New-Item -Path $k -Force | Out-Null; "
        "New-ItemProperty -Path $k -Name Value -Value 'false' -PropertyType String -Force | Out-Null; "
        "New-ItemProperty -Path $k -Name Type -Value 'xs:boolean' -PropertyType String -Force | Out-Null; "
        "New-ItemProperty -Path $k -Name Final -Value 1 -PropertyType DWord -Force | Out-Null }; "
        "if (Get-Service LibreOfficeMaintenance -ErrorAction SilentlyContinue) { "
        "Stop-Service LibreOfficeMaintenance -ErrorAction SilentlyContinue; Set-Service LibreOfficeMaintenance -StartupType Disabled }; "
        "'LibreOffice ' + (Get-Item 'C:\\Program Files\\LibreOffice\\program\\soffice.exe').VersionInfo.ProductVersion + ', online update off'"
    ))
    print(health)
    if health.get("returncode") != 0:
        sys.exit("Could not turn LibreOffice's online update off: %s" % health)

    # Chrome 136+ ignores --remote-debugging-port on its default profile folder: the arena's Chrome launches get this
    # junction to the same folder as their --user-data-dir (patch_run.py, patch_setup), so CDP answers again and the
    # judges that read "User Data" read the same profile.
    chrome = powershell(server, (
        "$ud = Join-Path $env:LOCALAPPDATA 'Google\\Chrome\\User Data'; $j = 'C:\\Users\\Docker\\ChromeDebugProfile'; "
        "if (-not (Test-Path $j)) { cmd /c mklink /J \"$j\" \"$ud\" | Out-Null }; "
        "if ((Get-Item $j).Target -notcontains $ud) { throw ('unexpected ' + $j) }; 'Chrome debug profile junction ok'"))
    print(chrome)
    if chrome.get("returncode") != 0:
        sys.exit("Could not create Chrome's debug profile junction: %s" % chrome)

    print(powershell(server, "New-Item -ItemType Directory -Force '%s' | Out-Null; 'ok'" % VM_DIR))
    if not a.no_nexus:
        deploy_nexus(server, a)
    deploy_observer(server, a)


def deploy_nexus(server, a):
    upload(server, a.zip, VM_DIR + r"\nexuswindows.zip")
    upload(server, a.bridge, VM_DIR + r"\nwbridge.py")
    out = powershell(server, (
        "$ErrorActionPreference='Stop'; "
        "if (Test-Path '{d}\\engine') {{ Remove-Item -Recurse -Force '{d}\\engine' }}; "
        "Expand-Archive -Force '{d}\\nexuswindows.zip' '{d}'; "
        "$v = (Get-Item '{d}\\engine\\NexusWindows.exe').VersionInfo.ProductVersion; "
        "$rule = 'NexusWaaBridge'; "
        "if (-not (Get-NetFirewallRule -Name $rule -ErrorAction SilentlyContinue)) {{ "
        "New-NetFirewallRule -Name $rule -DisplayName $rule -Direction Inbound -Protocol TCP -LocalPort {port} -Action Allow -Profile Any | Out-Null }}; "
        # The arena server's own Python (PATH also holds LibreOffice's Python, first on 16/12/2026).
        "$server = Get-CimInstance Win32_Process | Where-Object {{ $_.CommandLine -like '*server\\main.py*' -and $_.ExecutablePath -like '*python*' }} | Select-Object -First 1; "
        "if (-not $server) {{ throw 'arena server process not found' }}; "
        "$pyw = Join-Path (Split-Path $server.ExecutablePath) 'pythonw.exe'; "
        "if (-not (Test-Path $pyw)) {{ throw ('no pythonw.exe next to ' + $server.ExecutablePath) }}; "
        "\"engine $v; pythonw $pyw\""
    ).format(d=VM_DIR, port=a.port))
    print(out)
    if out.get("returncode") != 0:
        sys.exit("NexusWindows install in the VM failed: %s" % out)
    pythonw = out["output"].strip().split("pythonw ")[-1]
    r = requests.post(server + "/setup/launch", json={"command": '"%s" "%s\\nwbridge.py"' % (pythonw, VM_DIR), "shell": True}, timeout=60)
    print(r.text)
    if not bridge_up(a.ip, a.port, 60):
        log = powershell(server, "Get-Content -Tail 20 '%s\\bridge.log' -ErrorAction SilentlyContinue" % VM_DIR)
        sys.exit("The NexusWindows bridge did not start in the VM: %s" % log)
    print("NexusWindows bridge ready on %s:%d" % (a.ip, a.port))


def deploy_observer(server, a):

    # The scripted bench's observer (bench/Compare, `NexusCompare watch`): low-level hooks and foreground sampling,
    # the same probes as the bench's 3 axes, measured around each step's tool calls by the agent.
    upload(server, a.compare, VM_DIR + r"\compare.zip")
    out = powershell(server, (
        "$ErrorActionPreference='Stop'; "
        "Get-Process NexusCompare -ErrorAction SilentlyContinue | Stop-Process -Force; "
        "if (Test-Path '{d}\\compare') {{ Remove-Item -Recurse -Force '{d}\\compare' }}; "
        "Expand-Archive -Force '{d}\\compare.zip' '{d}\\compare'; "
        "$rule = 'NexusWaaWatch'; "
        "if (-not (Get-NetFirewallRule -Name $rule -ErrorAction SilentlyContinue)) {{ "
        "New-NetFirewallRule -Name $rule -DisplayName $rule -Direction Inbound -Protocol TCP -LocalPort {port} -Action Allow -Profile Any | Out-Null }}; "
        "'ok'"
    ).format(d=VM_DIR, port=a.watch_port))
    if out.get("returncode") != 0:
        sys.exit("The bench observer install in the VM failed: %s" % out)
    r = requests.post(server + "/setup/launch", json={
        "command": '"%s\\compare\\NexusCompare.exe" watch --port %d' % (VM_DIR, a.watch_port), "shell": True}, timeout=60)
    print(r.text)
    if not bridge_up(a.ip, a.watch_port, 60):
        sys.exit("The bench observer did not start in the VM")
    print("Bench observer ready on %s:%d" % (a.ip, a.watch_port))


if __name__ == "__main__":
    main()
