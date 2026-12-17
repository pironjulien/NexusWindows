"""Compares two results folders of the same tasks: a replay (waa.ps1 -Replay) against the run it replayed, or two
replays of the same run with two engines. Per task, the two scores; per call, the engine's answers: the marks of each
step (✓ = ~ ✗) and every refusal or failure message, sorted by the five recurring problems of failures-full.md. A call
that had a ✓ and has fewer ✓ in the second folder is a blocking regression. A change is kept only when it loses no task
and no ✓.

    python3 replay_compare.py <reference results folder> <candidate results folder> [--json out.json]
"""
import json
import os
import re
import sys

# The five recurring NexusWindows problems of failures-full.md, by the messages the engine gives for them.
PROBLEMS = [
    ("menus", re.compile(r"No Win32 menu bar|No physical fallback for menu|Alt/Windows keys have no safe|"
                         r"Alt alone has no safe|menu .*could not be opened", re.I)),
    ("shortcuts", re.compile(r"shares the foreground thread: posted keys refused|keyboard focus cannot be verified|"
                             r"Keyboard focus is ambiguous|named key target is not focused", re.I)),
    ("guards", re.compile(r"changed since look|Interface structure changed|Observation already consumed|"
                          r"Stale screenshot id|Same batch already sent|differs from the last look", re.I)),
    ("batch-cut", re.compile(r"no step will be replayed automatically|completed 0/", re.I)),
    ("identity", re.compile(r"control identity changed|no stable runtime identity|no stable semantic selector|"
                            r"exceeds inspection bound|not readable in the background|Unexpected HRESULT", re.I)),
]
MARKS = ("✓", "=", "~", "✗")


# A recorded window id the replay could not map to a window of the same title (its title changed): the replay's own
# limit, counted apart from the engine's answers.
REPLAY_WINDOW = re.compile(r"No window matches")


def problem_of(message):
    if REPLAY_WINDOW.search(message or ""):
        return "unmapped-window"
    for name, pattern in PROBLEMS:
        if pattern.search(message or ""):
            return name
    return "other"


def _texts(result):
    c = result.get("content")
    if isinstance(c, str):
        return [c]
    return [x.get("text", "") for x in (c or []) if isinstance(x, dict)]


def call_outcomes(record):
    """The engine's answers in one transcript record: mark counts and the messages of failures and refusals."""
    marks = {m: 0 for m in MARKS}
    messages = []
    for result in record.get("results") or []:
        for text in _texts(result):
            head = text.split("\n", 1)[0].strip()
            if head.startswith("{"):
                try:
                    data = json.loads(head)
                except ValueError:
                    continue
                for step in data.get("steps") or []:
                    mark = step.get("mark")
                    if mark in marks:
                        marks[mark] += 1
                    if mark == "✗" or step.get("status") in ("refused", "failed"):
                        messages.append(step.get("message") or step.get("status") or "")
            elif head.startswith(("Tool error", "Refused", "Unexpected HRESULT", "Target ", "The ", "Same batch",
                                  "Interface structure", "This ", "No window", "Postcondition", "Ambiguous",
                                  "Observation", "Stale", "within:", "Region outside")):
                messages.append(head)
    return marks, messages


def load(folder):
    with open(os.path.join(folder, "summary.json"), encoding="utf-8") as f:
        tasks = json.load(f)["tasks"]
    scores = {(t["domain"], t["task"]): t["score"] for t in tasks}
    calls = {}
    for key in scores:
        path = os.path.join(folder, "tasks", key[0], key[1], "nexus-transcript.jsonl")
        steps = {}
        if os.path.exists(path):
            with open(path, encoding="utf-8") as f:
                for line in f:
                    if line.strip():
                        r = json.loads(line)
                        if r.get("tool_uses") and not r.get("scrubbed"):
                            steps[r.get("step")] = call_outcomes(r)
        calls[key] = steps
    return scores, calls


def compare(reference, candidate):
    ref_scores, ref_calls = load(reference)
    new_scores, new_calls = load(candidate)
    out = {"tasks": 0, "won": [], "lost": [], "score_ref": 0.0, "score_new": 0.0,
           "marks_ref": {m: 0 for m in MARKS}, "marks_new": {m: 0 for m in MARKS},
           "problems": {}, "check_regressions": []}
    for key, new in new_scores.items():
        if key not in ref_scores or new is None or ref_scores[key] is None:
            continue
        out["tasks"] += 1
        old = ref_scores[key]
        out["score_ref"] += old
        out["score_new"] += new
        if new > old:
            out["won"].append([key[0], key[1], old, new])
        elif new < old:
            out["lost"].append([key[0], key[1], old, new])
        a, b = ref_calls.get(key, {}), new_calls.get(key, {})
        for step in sorted(set(a) | set(b), key=lambda s: (s is None, s)):
            (ma, ga), (mb, gb) = a.get(step, ({m: 0 for m in MARKS}, [])), b.get(step, ({m: 0 for m in MARKS}, []))
            for m in MARKS:
                out["marks_ref"][m] += ma[m]
                out["marks_new"][m] += mb[m]
            if mb["✓"] < ma["✓"]:
                out["check_regressions"].append([key[0], key[1], step, ma, mb, gb[:2]])
            ca, cb = {}, {}
            for g in ga:
                ca[problem_of(g)] = ca.get(problem_of(g), 0) + 1
            for g in gb:
                cb[problem_of(g)] = cb.get(problem_of(g), 0) + 1
            for p in set(ca) | set(cb):
                row = out["problems"].setdefault(p, {"ref": 0, "new": 0, "gone": 0, "appeared": 0})
                row["ref"] += ca.get(p, 0)
                row["new"] += cb.get(p, 0)
                row["gone"] += max(0, ca.get(p, 0) - cb.get(p, 0))
                row["appeared"] += max(0, cb.get(p, 0) - ca.get(p, 0))
    return out


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    out = compare(argv[0], argv[1])
    print("tasks compared: %d; score %.1f -> %.1f; won %d, lost %d" % (
        out["tasks"], out["score_ref"], out["score_new"], len(out["won"]), len(out["lost"])))
    print("marks: " + ", ".join("%s %d -> %d" % (m, out["marks_ref"][m], out["marks_new"][m]) for m in MARKS))
    print("problem      ref  new  gone  appeared")
    for name in [p for p, _ in PROBLEMS] + ["other", "unmapped-window"]:
        r = out["problems"].get(name, {"ref": 0, "new": 0, "gone": 0, "appeared": 0})
        print("%-11s %4d %4d %5d %9d" % (name, r["ref"], r["new"], r["gone"], r["appeared"]))
    print("calls that lost a ✓ (blocking): %d" % len(out["check_regressions"]))
    for d, t, step, ma, mb, msgs in out["check_regressions"]:
        print("  %s/%s step %s: ✓ %d -> %d %s" % (d, t, step, ma["✓"], mb["✓"], msgs))
    for d, t, o, n in out["won"]:
        print("  won  %s/%s %s -> %s" % (d, t, o, n))
    for d, t, o, n in out["lost"]:
        print("  LOST %s/%s %s -> %s" % (d, t, o, n))
    if "--json" in argv:
        with open(argv[argv.index("--json") + 1], "w", encoding="utf-8") as f:
            json.dump(out, f, ensure_ascii=False, indent=1)
    return 1 if out["lost"] or out["check_regressions"] else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
