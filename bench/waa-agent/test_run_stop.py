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
        self.assertIsNotNone(run_stop.api_refusal(StatusError(400, "You have reached your specified API usage limits. You will regain access on 2027-02-01 at 00:00 UTC.")))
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


def _agent_module():
    """nexus_claude/agent.py without the SDK nor the arena, which this workstation does not have."""
    package = types.ModuleType("mm_agents"); inner = types.ModuleType("mm_agents.nexus_claude")
    saved = {name: sys.modules.get(name) for name in ("anthropic", "mm_agents", "mm_agents.nexus_claude", "mm_agents.nexus_claude.run_stop")}
    sys.modules.update({"anthropic": types.ModuleType("anthropic"), "mm_agents": package, "mm_agents.nexus_claude": inner,
                        "mm_agents.nexus_claude.run_stop": run_stop})
    try:
        import agent
        return agent
    finally:
        for name, module in saved.items():
            if module is None:
                sys.modules.pop(name, None)
            else:
                sys.modules[name] = module


class _Block:
    def __init__(self, **fields):
        self.fields = fields

    def model_dump(self, exclude_none=True):
        return dict(self.fields)


class AgentTests(unittest.TestCase):
    def setUp(self):
        self.agent = _agent_module()

    def step(self, stop_reason, blocks):
        a = self.agent.NexusClaudeAgent.__new__(self.agent.NexusClaudeAgent)
        a.vm_ip, a.max_steps, a.ran = "", 15, []
        a.step, a.finished, a.finish_status, a.refusals = 1, None, None, {}
        a.messages = [{"role": "user", "content": "task"}]
        a.pending_results = [{"type": "text", "text": "go on"}]
        reply = types.SimpleNamespace(stop_reason=stop_reason, content=[_Block(**b) for b in blocks], usage=_Block())
        a._call_model = lambda: (reply, 0.0)
        a._transcript = lambda entry: None
        a._measured_tool = lambda name, arguments: a.ran.append(name) or {"text": "ok", "content": "ok", "is_error": False}
        a.predict("task", None)
        return a

    def test_a_reply_cut_short_runs_nothing_and_answers_every_call(self):
        call = {"type": "tool_use", "id": "t1", "name": "act", "input": {}}
        for reason in ("refusal", "max_tokens"):
            a = self.step(reason, [call])
            self.assertEqual([], a.ran)
            self.assertEqual("t1", a.pending_results[0]["tool_use_id"])
            self.assertTrue(a.pending_results[0]["is_error"])
        self.assertEqual("user", self.step("refusal", []).messages[-1]["role"])   # an empty reply is not sent back
        self.assertEqual(["act"], self.step("tool_use", [call]).ran)

    def test_a_cache_read_is_priced_as_the_model_bills_it(self):
        usage = types.SimpleNamespace(input_tokens=0, output_tokens=0, cache_creation_input_tokens=0, cache_read_input_tokens=1000000, iterations=None)
        for model, price in (("claude-opus-5-6", 0.2), ("claude-opus-5-5", 0.2), ("claude-opus-5", 0.5)):
            self.assertAlmostEqual(price, self.agent._price(model, types.SimpleNamespace(usage=usage))[0])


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
