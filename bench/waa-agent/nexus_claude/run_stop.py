"""Why a run stops before its last task, written for waa.ps1 and the chain (run-stop.json in the result folder).

Three reasons, each a SystemExit (run.py's per-task `except Exception` does not swallow it), so the run ends at once
with its summary written instead of going on task after task:
- "budget": the run's spending cap is reached (BudgetExhausted): a normal end, the chain goes on to the next run;
- "stop": the chain's stop file was touched after this run started (waa-chain.ps1 -Stop), checked between tasks;
- "api": the API refused the key or the account (401, 402, 403, or a 400 that says the credit balance is too low or the
  account's usage limit is reached):
  every later task would fail the same way, for hours, and no score could come of it (audit of 18/12/2026: before,
  each task logged the 401 and the next one started).

Standard library only: unit-tested without the Anthropic SDK (test_run_stop.py).
"""
import json
import os
import time

MARKER = "run-stop.json"


class RunStopped(SystemExit):
    """A run that ends before its last task, for the reason written in run-stop.json."""


def marker_path(ledger_path):
    return os.path.join(os.path.dirname(os.path.abspath(ledger_path)), MARKER)


def stop_run(ledger_path, reason, message, cls=RunStopped):
    """Writes run-stop.json next to the ledger and returns the exception to raise."""
    path = marker_path(ledger_path)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump({"reason": reason, "message": message,
                   "time": time.strftime("%Y-%m-%dT%H:%M:%S")}, f)
    return cls(message)


def stop_requested(environ=None):
    """The chain's stop file, touched after this run started (NEXUS_WAA_STOP_FILE, NEXUS_WAA_STOP_AFTER in seconds
    since the epoch, both from waa.ps1). A stop file older than the run is a former stop, already obeyed."""
    environ = os.environ if environ is None else environ
    path = environ.get("NEXUS_WAA_STOP_FILE")
    if not path or not os.path.exists(path):
        return False
    try:
        after = float(environ.get("NEXUS_WAA_STOP_AFTER", "0"))
    except ValueError:
        after = 0.0
    return os.path.getmtime(path) >= after


def check_stop_file(ledger_path, environ=None):
    """Between tasks: raises RunStopped when the chain asked to stop."""
    if stop_requested(environ):
        raise stop_run(ledger_path, "stop", "Stop requested (waa-chain.ps1 -Stop): the run ends before its next task")


def api_refusal(error):
    """The API's answer that no later call can succeed with this key or account, or None. Read from the SDK error's
    status code and message (anthropic.APIStatusError subclasses), without importing the SDK."""
    status = getattr(error, "status_code", None)
    text = str(error)
    if status in (401, 402, 403):
        return "the API refused the key or the account (HTTP %d): %s" % (status, text[:300])
    if status == 400 and ("credit balance" in text.lower() or "usage limits" in text.lower()):
        return "the API account has no credit left or reached its spending limit (HTTP 400): %s" % text[:300]
    return None
