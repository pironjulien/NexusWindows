"""Tests of replay_compare.py:  python -m unittest bench/waa-agent/test_replay_compare.py  (or run this file)."""
import json
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import replay_compare  # noqa: E402


def act_result(*steps):
    return {"content": [{"type": "text", "text": json.dumps({"status": "x", "steps": list(steps)})}]}


def step(mark, message=None):
    return {"mark": mark, "status": "failed" if mark == "✗" else "verified", "message": message}


def write_run(root, score, records):
    task = os.path.join(root, "tasks", "vlc", "t1")
    os.makedirs(task)
    with open(os.path.join(root, "summary.json"), "w", encoding="utf-8") as f:
        json.dump({"tasks": [{"domain": "vlc", "task": "t1", "score": score}]}, f)
    with open(os.path.join(task, "nexus-transcript.jsonl"), "w", encoding="utf-8") as f:
        for r in records:
            f.write(json.dumps(r, ensure_ascii=False) + "\n")


class ReplayCompareTests(unittest.TestCase):
    def test_messages_are_sorted_by_problem(self):
        self.assertEqual("menus", replay_compare.problem_of("No Win32 menu bar in this window"))
        self.assertEqual("identity", replay_compare.problem_of("Target is no longer present (control identity changed); inspect again"))
        self.assertEqual("guards", replay_compare.problem_of("Interface structure changed in the observed target/context"))
        self.assertEqual("shortcuts", replay_compare.problem_of("Needs the foreground: The target shares the foreground thread: posted keys refused"))
        self.assertEqual("other", replay_compare.problem_of("Window is disabled (a modal dialog may be open)"))
        self.assertEqual("unmapped-window", replay_compare.problem_of('No window matches "987108"; list windows'))

    def test_calls_are_compared_one_by_one_and_a_lost_check_blocks(self):
        with tempfile.TemporaryDirectory() as tmp:
            ref, new = os.path.join(tmp, "ref"), os.path.join(tmp, "new")
            use = [{"name": "act", "input": {}}]
            write_run(ref, 0.0, [
                {"step": 1, "tool_uses": use, "results": [act_result(step("✗", "control identity changed"))]},
                {"step": 2, "tool_uses": use, "results": [act_result(step("✓"))]},
            ])
            write_run(new, 1.0, [
                {"step": 1, "tool_uses": use, "results": [act_result(step("✓"))]},
                {"step": 2, "tool_uses": use, "results": [act_result(step("✗", "No Win32 menu bar"))]},
            ])
            out = replay_compare.compare(ref, new)
            self.assertEqual(1, len(out["won"]))
            self.assertEqual({"ref": 1, "new": 0, "gone": 1, "appeared": 0}, out["problems"]["identity"])
            self.assertEqual({"ref": 0, "new": 1, "gone": 0, "appeared": 1}, out["problems"]["menus"])
            self.assertEqual(1, len(out["check_regressions"]))
            self.assertEqual(2, out["check_regressions"][0][2])
            self.assertEqual(1, replay_compare.main([ref, new]))

    def test_a_plain_refusal_text_is_counted(self):
        marks, messages = replay_compare.call_outcomes({"results": [{"content": "The shown index has no stable runtime identity; no input sent"}]})
        self.assertEqual(0, marks["✗"])
        self.assertEqual("identity", replay_compare.problem_of(messages[0]))


if __name__ == "__main__":
    unittest.main()
