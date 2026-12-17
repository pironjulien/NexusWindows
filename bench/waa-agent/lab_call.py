"""Helpers for lab experiments (lab.ps1 -Action run): NexusWindows calls through the VM bridge and the arena server's
/setup routes, in the lab container. Standard library only.

    from lab_call import Nexus, ps, launch
    nw = Nexus(); print(nw.text("look", {"window": "LibreOffice Calc", "show": "elements"}))
"""
import json
import socket
import time
import urllib.request

VM = "20.20.20.21"
SERVER = "http://%s:5000" % VM


def _post(route, body, timeout=300):
    req = urllib.request.Request(SERVER + route, json.dumps(body).encode(), {"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        body = r.read().decode("utf-8", "replace")
    try:
        return json.loads(body)
    except ValueError:   # /setup/launch answers with plain text
        return {"output": body}


def ps(script, timeout=300):
    """A PowerShell script run by the arena server in the user's session; returns its output (stdout + stderr)."""
    out = _post("/setup/execute", {"command": ["powershell", "-NoProfile", "-Command", script], "shell": False}, timeout)
    return (out.get("output") or "") + (out.get("error") or "")


def launch(command):
    """Starts a program in the user's session without waiting (the arena's own /setup/launch)."""
    return _post("/setup/launch", {"command": command, "shell": True}, 60)


class Nexus:
    """One MCP session with a fresh NexusWindows (a new connection ends the bridge's previous one)."""

    def __init__(self, port=5055):
        self.sock = socket.create_connection((VM, port), timeout=10)
        self.buf, self.next = b"", 0
        self.request("initialize", {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "nexus-lab", "version": "1"}}, 180)
        self.sock.sendall(b'{"jsonrpc":"2.0","method":"notifications/initialized"}\n')

    def request(self, method, params, timeout):
        self.next += 1
        self.sock.sendall((json.dumps({"jsonrpc": "2.0", "id": self.next, "method": method, "params": params}) + "\n").encode())
        deadline = time.time() + timeout
        while True:
            while b"\n" not in self.buf:
                left = deadline - time.time()
                if left <= 0:
                    raise TimeoutError("%s: no answer in %d s" % (method, timeout))
                self.sock.settimeout(left)
                chunk = self.sock.recv(1 << 20)
                if not chunk:
                    raise ConnectionError("bridge closed")
                self.buf += chunk
            line, self.buf = self.buf.split(b"\n", 1)
            msg = json.loads(line)
            if "method" in msg and "id" in msg:
                self.sock.sendall((json.dumps({"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": "no"}}) + "\n").encode())
            elif msg.get("id") == self.next:
                if "error" in msg:
                    raise RuntimeError(json.dumps(msg["error"]))
                return msg.get("result", {})

    def wait_window(self, title, timeout=120):
        """The first window whose title contains `title`, waited for (an app's first start after boot is slow)."""
        deadline = time.time() + timeout
        while True:
            try:
                found = [w for w in json.loads(self.text("windows", {"filter": title})) if title in w.get("title", "")]
            except ValueError:
                found = []
            if found or time.time() > deadline:
                if not found:
                    raise TimeoutError("no window %r in %d s" % (title, timeout))
                return found[0]
            time.sleep(3)

    def text(self, tool, arguments, timeout=180):
        """The call's text blocks joined (images left out); a tool error is returned as its text too."""
        r = self.request("tools/call", {"name": tool, "arguments": arguments}, timeout)
        return "\n".join(c.get("text", "") for c in r.get("content", []) if c.get("type") == "text")
