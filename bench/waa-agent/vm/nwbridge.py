# Runs inside the WindowsAgentArena VM (its own Python, started by deploy_vm.py through the arena server's
# /setup/launch, so in the logged-on user's desktop session like the arena server itself).
# Relays one TCP connection at a time to a fresh `NexusWindows.exe --mcp --agent claude` (stdio MCP, one JSON-RPC
# message per line). A new connection ends the previous one: one MCP session per task, nothing shared between tasks.
# Standard library only; no console window (started with pythonw.exe), since the arena's close_all closes every
# titled window between tasks.
import os
import socket
import subprocess
import sys
import threading
import time

PORT = int(os.environ.get("NEXUS_BRIDGE_PORT", "5055"))
HERE = os.path.dirname(os.path.abspath(__file__))
ENGINE = os.path.join(HERE, "engine", "NexusWindows.exe")
LOG = os.path.join(HERE, "bridge.log")
CREATE_NO_WINDOW = 0x08000000

_current = {"conn": None, "proc": None}
_lock = threading.Lock()


def log(message):
    with open(LOG, "a", encoding="utf-8") as f:
        f.write("%s %s\n" % (time.strftime("%Y-%m-%dT%H:%M:%S"), message))


def _close(conn, proc):
    try:
        conn.close()
    except OSError:
        pass
    if proc is not None and proc.poll() is None:
        try:
            proc.stdin.close()
            proc.wait(5)
        except Exception:
            proc.kill()


def _pump_in(conn, proc):
    # socket -> engine stdin
    try:
        while True:
            data = conn.recv(65536)
            if not data:
                break
            proc.stdin.write(data)
            proc.stdin.flush()
    except (OSError, ValueError):
        pass
    finally:
        _close(conn, proc)


def _pump_out(conn, proc):
    # engine stdout -> socket
    try:
        while True:
            data = proc.stdout.read1(65536)
            if not data:
                break
            conn.sendall(data)
    except (OSError, ValueError):
        pass
    finally:
        _close(conn, proc)


def handle(conn, addr):
    with _lock:
        old_conn, old_proc = _current["conn"], _current["proc"]
        if old_conn is not None:
            log("new connection from %s replaces the previous session" % (addr,))
            _close(old_conn, old_proc)
        proc = subprocess.Popen(
            [ENGINE, "--mcp", "--agent", "claude"],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
            cwd=os.path.dirname(ENGINE), creationflags=CREATE_NO_WINDOW,
        )
        _current["conn"], _current["proc"] = conn, proc
    log("session from %s: engine pid %d" % (addr, proc.pid))
    threading.Thread(target=_pump_in, args=(conn, proc), daemon=True).start()
    threading.Thread(target=_pump_out, args=(conn, proc), daemon=True).start()


def main():
    if not os.path.exists(ENGINE):
        log("engine missing: " + ENGINE)
        sys.exit(1)
    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server.bind(("0.0.0.0", PORT))
    server.listen(4)
    log("listening on %d, engine %s" % (PORT, ENGINE))
    while True:
        conn, addr = server.accept()
        conn.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
        handle(conn, addr)


if __name__ == "__main__":
    main()
