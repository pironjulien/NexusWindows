"""Compares a replay (waa.ps1 -Replay) with the run it replayed: per task, the recorded score and the replay's, and per
step, the recorded marks against the new ones. A change is kept only when it wins tasks or steps and loses none.

    python3 replay_compare.py <recorded results folder> <replay results folder>
"""
import json
import os
import sys


def scores(folder):
    with open(os.path.join(folder, "summary.json"), encoding="utf-8") as f:
        return {(t["domain"], t["task"]): t["score"] for t in json.load(f)["tasks"]}


def step_marks(folder, domain, task):
    path = os.path.join(folder, "tasks", domain, task, "nexus-transcript.jsonl")
    out = []
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            for line in f:
                r = json.loads(line)
                if (r.get("logs") or {}).get("replay"):
                    out.append(r["logs"]["replay"])
    return out


def main(recorded, replay):
    before, after = scores(recorded), scores(replay)
    won, lost, same = [], [], 0
    steps_better = steps_worse = 0
    for key, new in after.items():
        if new is None:
            continue
        old = before.get(key) or 0
        if new > old:
            won.append((key, old, new))
        elif new < old:
            lost.append((key, old, new))
        else:
            same += 1
        for s in step_marks(replay, *key):
            rec, now = s.get("recorded") or {}, s.get("new") or {}
            bad = lambda m: m.get("✗", 0) + m.get("error", 0)
            if bad(now) < bad(rec):
                steps_better += 1
            elif bad(now) > bad(rec):
                steps_worse += 1
    print("tasks replayed: %d; won %d, lost %d, unchanged %d" % (len(won) + len(lost) + same, len(won), len(lost), same))
    print("steps with fewer failures: %d; with more: %d" % (steps_better, steps_worse))
    for (d, t), o, n in won:
        print("  won  %s/%s %s -> %s" % (d, t, o, n))
    for (d, t), o, n in lost:
        print("  LOST %s/%s %s -> %s" % (d, t, o, n))
    return 1 if lost else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2]))
