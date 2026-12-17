"""Replay of a recorded run without a model: the NexusWindows tool calls of a transcript, sent again to the engine under
test, inside the arena's own loop (setup, step limit, evaluator unchanged). Free (no API call), deterministic in what
it sends, it tells whether an engine change wins on the very gestures the agent made, and whether it loses elsewhere.

What changes from the recording, because it cannot be the same twice:
- window ids: a recorded numeric window is mapped to the current window with the same title (the recording names each
  id with its title in its results); a « (popup) » to the newest one of the same owner;
- observation and screenshot ids: dropped, so each act is checked against this session's latest look and image.
Everything else of each call (steps, targets, [N] indexes, points) is sent as recorded. The finish of the recording
ends the task with the same arena action (DONE / FAIL). Each step's new result is compared with the recorded one in
the transcript (`replay` field: recorded mark tally, new mark tally).

Environment: NEXUS_WAA_REPLAY = the folder of the recorded run (with tasks/<domain>/<id>/nexus-transcript.jsonl).
"""
import json
import os
import re

from mm_agents.nexus_claude.agent import NexusClaudeAgent, logger

WINDOW_TITLE = re.compile(r'^window (\d+) "(.*?)"', re.M)


def _texts(result):
    c = result.get("content")
    if isinstance(c, str):
        return [c]
    return [x.get("text", "") for x in (c or []) if isinstance(x, dict)]


def _marks(texts):
    tally = {}
    for t in texts:
        head = t.split("\n", 1)[0].strip()
        if head.startswith("{"):
            try:
                for k, v in (json.loads(head).get("tally") or {}).items():
                    tally[k] = tally.get(k, 0) + v
            except ValueError:
                pass
        elif t.startswith(("Tool error", "Refused")) or "Unexpected HRESULT" in t:
            tally["error"] = tally.get("error", 0) + 1
    return tally


class ReplayAgent(NexusClaudeAgent):
    def __init__(self, replay_dir=None, **kwargs):
        os.environ.setdefault("ANTHROPIC_API_KEY", "replay-makes-no-api-call")
        kwargs.setdefault("budget_usd", 0)
        super().__init__(**kwargs)
        self.replay_dir = replay_dir or os.environ["NEXUS_WAA_REPLAY"]
        self.recorded = []

    def begin_task(self, domain, example_id, result_dir):
        super().begin_task(domain, example_id, result_dir)
        path = os.path.join(self.replay_dir, "tasks", domain, example_id, "nexus-transcript.jsonl")
        self.recorded = []
        if os.path.exists(path):
            with open(path, encoding="utf-8") as f:
                self.recorded = [json.loads(line) for line in f if line.strip()]
        # Titles of the recorded window ids, from every recorded result that names one.
        self.titles = {}
        for record in self.recorded:
            for result in record.get("results") or []:
                for text in _texts(result):
                    for wid, title in WINDOW_TITLE.findall(text):
                        self.titles.setdefault(wid, title)
                    head = text.strip()
                    if head.startswith("[{") and '"hwnd"' in head:
                        try:
                            for w in json.loads(head):
                                self.titles.setdefault(str(w.get("id")), w.get("title", ""))
                        except ValueError:
                            pass

    def _current_windows(self):
        out = self._tool("windows", {})
        try:
            return json.loads(out["text"])
        except ValueError:
            return []

    def _map_window(self, value):
        text = str(value)
        if not text.isdigit():
            return value
        title = self.titles.get(text)
        if not title:
            return value
        windows = self._current_windows()
        same = [w for w in windows if w.get("title") == title]
        if title == "(popup)" and same:
            return same[-1]["id"]
        return same[0]["id"] if same else value

    def _rewrite(self, name, arguments):
        args = json.loads(json.dumps(arguments or {}))
        args.pop("observation", None)
        for key in ("window", "hwnd"):
            if key in args:
                args[key] = self._map_window(args[key])
        for step in args.get("steps") or []:
            if isinstance(step, dict):
                step.pop("screenshotId", None)
                step.pop("observation", None)
        return args

    def predict(self, instruction, obs):
        self.step += 1
        self.step_measures = []
        if self.step == 1:
            self.bridge.connect()
        record = self.recorded[self.step - 1] if self.step - 1 < len(self.recorded) else None
        actions, logs = [], {"step": self.step}
        if record is None:
            # Recording ended without a finish (its steps ran out): the arena's step limit ends this task too.
            return "", [], logs, None
        results = []
        for use in record.get("tool_uses") or []:
            if use["name"] == "finish":
                status = (use.get("input") or {}).get("status")
                self.finish_status = status
                actions = ["FAIL"] if status == "infeasible" else ["DONE"]
                continue
            if actions:
                break
            out = self._measured_tool(use["name"], self._rewrite(use["name"], use.get("input")))
            results.append({"type": "tool_result", "content": out["content"]})
        recorded_marks = {}
        for result in record.get("results") or []:
            for k, v in _marks(_texts(result)).items():
                recorded_marks[k] = recorded_marks.get(k, 0) + v
        new_marks = {}
        for result in results:
            for k, v in _marks(_texts(result)).items():
                new_marks[k] = new_marks.get(k, 0) + v
        logs.update({"finish": self.finish_status, "replay": {"recorded": recorded_marks, "new": new_marks}})
        self._transcript({"step": self.step, "replayed": True, "tool_uses": record.get("tool_uses"),
                          "results": [{"content": r["content"] if isinstance(r["content"], str) else
                                       [c for c in r["content"] if c.get("type") == "text"]} for r in results],
                          "logs": logs, "actions": actions})
        logger.info("replay step %d: recorded %s, new %s", self.step, recorded_marks, new_marks)
        return "", actions, logs, None
