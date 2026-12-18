"""Checks the run's early stops (nexus_claude/run_stop.py) and what summarize.py says of them and of the rehearsal gate."""
import json
import os
import subprocess
import sys
import tempfile
import time
import types
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "nexus_claude"))
import run_stop  # noqa: E402


class StatusError(Exception):
    def __init__(self, status, text):
        super().__init__(text)
        self.status_code = status


class RunStopTests(unittest.TestCase):
    def test_refusals_that_no_later_call_can_pass_stop_the_run(self):
        for status in (401, 402, 403):
            self.assertIsNotNone(run_stop.api_refusal(StatusError(status, "invalid x-api-key")))
        self.assertIsNotNone(run_stop.api_refusal(StatusError(400, "Your credit balance is too low to access the Anthropic API.")))
        # A bad request of one call, an overload or a rate limit is that call's failure, not the run's end.
        for status, text in ((400, "messages: text content blocks must be non-empty"), (429, "rate limited"), (529, "overloaded"), (None, "connection reset")):
            self.assertIsNone(run_stop.api_refusal(StatusError(status, text)))

    def test_the_reason_is_written_next_to_the_ledger(self):
        folder = tempfile.mkdtemp()
        ledger = os.path.join(folder, "cost-ledger.jsonl")
        error = run_stop.stop_run(ledger, "api", "the API refused the key")
        self.assertIsInstance(error, SystemExit)
        with open(os.path.join(folder, "run-stop.json"), encoding="utf-8") as f:
            self.assertEqual("api", json.load(f)["reason"])

    def test_only_a_stop_file_touched_after_the_run_started_stops_it(self):
        folder = tempfile.mkdtemp()
        stop = os.path.join(folder, "chain.stop")
        ledger = os.path.join(folder, "cost-ledger.jsonl")
        env = {"NEXUS_WAA_STOP_FILE": stop, "NEXUS_WAA_STOP_AFTER": str(int(time.time()))}
        self.assertFalse(run_stop.stop_requested(env))   # no stop file
        with open(stop, "w") as f:
            f.write("x")
        os.utime(stop, (time.time() - 3600, time.time() - 3600))
        self.assertFalse(run_stop.stop_requested(env))   # a former stop, older than the run
        run_stop.check_stop_file(ledger, env)
        os.utime(stop, None)
        self.assertTrue(run_stop.stop_requested(env))
        with self.assertRaises(SystemExit):
            run_stop.check_stop_file(ledger, env)
        with open(os.path.join(folder, "run-stop.json"), encoding="utf-8") as f:
            self.assertEqual("stop", json.load(f)["reason"])
        self.assertFalse(run_stop.stop_requested({}))    # no stop file named: never stopped


def _act(mark):
    head = json.dumps({"status": "success", "steps": [{"status": "verified" if mark == "✓" else "sent-unconfirmed", "mark": mark}]})
    return {"type": "tool_result", "content": [{"type": "text", "text": head}]}


class SummaryTests(unittest.TestCase):
    def run_summary(self, tasks, stop=None):
        folder = tempfile.mkdtemp()
        planned = {}
        for domain, task, score, last_mark in tasks:
            planned.setdefault(domain, []).append(task)
            path = os.path.join(folder, "tasks", domain, task)
            os.makedirs(path)
            with open(os.path.join(path, "result.txt"), "w") as f:
                f.write(str(score))
            with open(os.path.join(path, "nexus-transcript.jsonl"), "w", encoding="utf-8") as f:
                f.write(json.dumps({"step": 1, "results": [_act(last_mark)], "logs": {"finish": None}, "actions": []}) + "\n")
                f.write(json.dumps({"step": 2, "results": [], "logs": {"finish": "done"}, "actions": ["DONE"]}) + "\n")
        with open(os.path.join(folder, "tasks.json"), "w") as f:
            json.dump(planned, f)
        if stop:
            with open(os.path.join(folder, "run-stop.json"), "w") as f:
                json.dump(stop, f)
        subprocess.run([sys.executable, os.path.join(HERE, "summarize.py"), "--result-dir", folder, "--tasks",
                        os.path.join(folder, "tasks.json"), "--model", "m", "--client-dir", folder], check=True, capture_output=True)
        with open(os.path.join(folder, "summary.json"), encoding="utf-8") as f:
            return json.load(f)

    def test_a_false_success_right_after_a_nexuswindows_check_is_counted_apart(self):
        s = self.run_summary([("notepad", "a", 0, "✓"), ("notepad", "b", 0, "~"), ("notepad", "c", 1, "✓")])
        self.assertEqual(2, s["axes"]["false_successes"])
        self.assertEqual(1, s["axes"]["false_successes_after_check"])
        self.assertIsNone(s["stopped"])

    def test_the_reason_a_run_stopped_early_is_in_its_summary(self):
        s = self.run_summary([("notepad", "a", 1, "~")], stop={"reason": "budget", "message": "Budget cap reached"})
        self.assertEqual("budget", s["stopped"]["reason"])


if __name__ == "__main__":
    unittest.main()
