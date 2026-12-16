"""Score, cost and time of a nexus-claude arena run, from the arena's own result.txt files and the agent's ledger.

Writes summary.json and summary.md in the result folder. The 12 rehearsal tasks (rehearsal.json, used while the
agent was developed) are reported apart as well, so the score can be read with and without them.

    python summarize.py --result-dir /results --tasks evaluation_examples_windows/test_all.json --model claude-opus-5-5
"""
import argparse
import datetime
import json
import os
import statistics

HERE = os.path.dirname(os.path.abspath(__file__))
FULL_SET = 154


def load_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--result-dir", required=True)
    p.add_argument("--tasks", required=True)
    p.add_argument("--model", required=True)
    p.add_argument("--client-dir", default="/client")
    a = p.parse_args()

    tasks_path = a.tasks if os.path.isabs(a.tasks) else os.path.join(a.client_dir, a.tasks)
    planned = load_json(tasks_path)
    rehearsal = load_json(os.path.join(HERE, "rehearsal.json"))
    rehearsal_ids = {i for k, ids in rehearsal.items() if not k.startswith("_") for i in ids}
    base = os.path.join(a.result_dir, "pyautogui", "screenshot", a.model, "0")

    ledger = []
    ledger_path = os.path.join(a.result_dir, "cost-ledger.jsonl")
    if os.path.exists(ledger_path):
        with open(ledger_path, encoding="utf-8") as f:
            ledger = [json.loads(line) for line in f if line.strip()]
    by_task = {}
    for e in ledger:
        t = by_task.setdefault(e.get("task"), {"cost": 0.0, "calls": 0, "first": e["time"], "last": e["time"]})
        t["cost"] += e.get("cost_usd", 0.0)
        t["calls"] += 1
        t["last"] = e["time"]

    rows = []
    for domain, ids in planned.items():
        for example_id in ids:
            folder = os.path.join(base, domain, example_id)
            result_file = os.path.join(folder, "result.txt")
            score = None
            if os.path.exists(result_file):
                try:
                    score = float(open(result_file, encoding="utf-8").read().strip())
                except ValueError:
                    score = 0.0
            finish = None
            transcript = os.path.join(folder, "nexus-transcript.jsonl")
            if os.path.exists(transcript):
                with open(transcript, encoding="utf-8") as f:
                    for line in f:
                        actions = json.loads(line).get("actions") or []
                        if actions:
                            finish = actions[0]
            t = by_task.get(example_id, {})
            seconds = None
            if t:
                seconds = (datetime.datetime.fromisoformat(t["last"]) - datetime.datetime.fromisoformat(t["first"])).total_seconds()
            rows.append({"domain": domain, "task": example_id, "score": score, "finish": finish,
                         "cost_usd": round(t.get("cost", 0.0), 4), "model_calls": t.get("calls", 0),
                         "agent_seconds": seconds, "rehearsal": example_id in rehearsal_ids})

    done = [r for r in rows if r["score"] is not None]
    costs = [r["cost_usd"] for r in done if r["model_calls"]]
    total_cost = sum(e.get("cost_usd", 0.0) for e in ledger)
    score = sum(r["score"] for r in done)
    held_out = [r for r in done if not r["rehearsal"]]
    domains = {}
    for r in done:
        d = domains.setdefault(r["domain"], {"n": 0, "score": 0.0})
        d["n"] += 1
        d["score"] += r["score"]
    mean_cost = statistics.mean(costs) if costs else 0.0
    summary = {
        "model": a.model, "tasks_planned": len(rows), "tasks_evaluated": len(done),
        "score": round(score, 3), "success_rate": round(score / len(done), 4) if done else None,
        "score_without_rehearsal_tasks": round(sum(r["score"] for r in held_out), 3), "held_out_evaluated": len(held_out),
        "cost_total_usd": round(total_cost, 4), "cost_per_task_mean_usd": round(mean_cost, 4),
        "cost_per_task_median_usd": round(statistics.median(costs), 4) if costs else 0.0,
        "cost_projection_154_usd": round(mean_cost * FULL_SET, 2),
        "domains": domains, "tasks": rows,
    }
    with open(os.path.join(a.result_dir, "summary.json"), "w", encoding="utf-8") as f:
        json.dump(summary, f, indent=1)
    lines = ["# nexus-claude on WindowsAgentArena: %s" % a.model, "",
             "Evaluated %d/%d tasks; score %.1f (%.1f %%); without the rehearsal tasks %.1f/%d." % (
                 len(done), len(rows), score, 100 * score / len(done) if done else 0,
                 summary["score_without_rehearsal_tasks"], len(held_out)),
             "Cost %.2f $ (mean %.3f $/task, median %.3f $), projection for 154 tasks: %.0f $." % (
                 total_cost, mean_cost, summary["cost_per_task_median_usd"], summary["cost_projection_154_usd"]),
             "", "| Domain | Task | Score | Finish | Calls | Cost $ | Agent s |", "|---|---|---|---|---|---|---|"]
    for r in rows:
        lines.append("| %s | %s%s | %s | %s | %d | %.3f | %s |" % (
            r["domain"], r["task"], " (rehearsal)" if r["rehearsal"] else "",
            "-" if r["score"] is None else "%g" % r["score"], r["finish"] or "-", r["model_calls"], r["cost_usd"],
            "-" if r["agent_seconds"] is None else "%.0f" % r["agent_seconds"]))
    with open(os.path.join(a.result_dir, "summary.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines[:4]))


if __name__ == "__main__":
    main()
