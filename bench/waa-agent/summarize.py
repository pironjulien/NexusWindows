"""Score, cost and time of a nexus-claude arena run, from the arena's own result.txt files and the agent's ledger.

Writes summary.json and summary.md in the result folder. The 12 rehearsal tasks (rehearsal.json, used while the
agent was developed) are reported apart as well, so the score can be read with and without them.

    python summarize.py --result-dir /results --tasks evaluation_examples_windows/test_all.json --model claude-opus-5-6
"""
import argparse
import datetime
import json
import os
import re
import statistics

HERE = os.path.dirname(os.path.abspath(__file__))
FULL_SET = 154


def load_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def _routes(results):
    """The input route NexusWindows reports for each act step it ran (the step's "technique": background:* for
    messages, UI Automation or posted input; physical:* for the real mouse or keyboard)."""
    counts = {}
    for b in results:
        c = b.get("content")
        texts = [c] if isinstance(c, str) else [x.get("text", "") for x in (c or []) if isinstance(x, dict)]
        for t in texts:
            head = t.split("\n", 1)[0].strip()
            if not head.startswith("{"):
                continue
            try:
                steps = json.loads(head).get("steps") or []
            except ValueError:
                continue
            for s in steps:
                technique = s.get("technique") if isinstance(s, dict) else None
                if technique:
                    counts[technique] = counts.get(technique, 0) + 1
    return counts

def _act_steps(results):
    """The steps of the last act result among these tool results (its first line is the act's JSON), or None."""
    last = None
    for b in results:
        c = b.get("content")
        texts = [c] if isinstance(c, str) else [x.get("text", "") for x in (c or []) if isinstance(x, dict)]
        for t in texts:
            head = t.split("\n", 1)[0].strip()
            if not head.startswith("{"):
                continue
            try:
                steps = json.loads(head).get("steps")
            except ValueError:
                continue
            if isinstance(steps, list):
                last = [s for s in steps if isinstance(s, dict)]
    return last


def axes(done):
    """The scripted bench's 3 axes, per run: tasks where the bench observer (hooks) saw real mouse, injected keys,
    another window held in front; plus NexusWindows' own route reports and the false successes."""
    measured = [r for r in done if r["intrusion"] and r["intrusion"].get("measured")]
    launches = [r["intrusion"].get("launch") or {} for r in measured]
    return {
        "launch_calls": sum(l.get("calls", 0) for l in launches),
        "launch_foreground_held": sum(l.get("foregroundHeld", 0) for l in launches),
        "launch_foreground_tasks": sum(1 for l in launches if l.get("foregroundHeld", 0)),
        "launch_mouse_events": sum(l.get("injectedMouseEvents", 0) for l in launches),
        "launch_key_events": sum(l.get("injectedKeyEvents", 0) for l in launches),
        "launch_held_by": sorted({h.split(" for ")[0].split(" ms ", 1)[-1] for l in launches for h in l.get("heldBy", [])}),
        "held_by": sorted({h.split(" for ")[0].split(" ms ", 1)[-1] for r in measured for h in r["intrusion"].get("heldBy", [])}),
        "blocked": sum(1 for r in done if r.get("finish_status") == "blocked"),
        "tasks": len(done), "tasks_measured_by_hooks": len(measured),
        "mouse_tasks": sum(1 for r in measured if r["intrusion"]["injectedMouseEvents"] or r["intrusion"]["cursorMoved"]),
        "mouse_events": sum(r["intrusion"]["injectedMouseEvents"] for r in measured),
        "keyboard_tasks": sum(1 for r in measured if r["intrusion"]["injectedKeyEvents"]),
        "key_events": sum(r["intrusion"]["injectedKeyEvents"] for r in measured),
        "foreground_tasks": sum(1 for r in measured if r["intrusion"]["foregroundHeld"]),
        "foreground_held": sum(r["intrusion"]["foregroundHeld"] for r in measured),
        "real_input_steps": sum(r["real_input_steps"] for r in done),
        "background_steps": sum(r["background_steps"] for r in done),
        "real_input_tasks": sum(1 for r in done if r["real_input_steps"]),
        "false_successes": sum(1 for r in done if r["false_success"]),
        # False successes that came right after a NexusWindows ✓ (the agent's last act before « done » had a step NexusWindows
        # said it verified): the ones that may come from the tool rather than the model; the rehearsal gate wants 0.
        "false_successes_after_check": sum(1 for r in done if r["false_success"] and r.get("done_after_check")),
        "routes": {k: sum(r["routes"].get(k, 0) for r in done) for k in sorted({k for r in done for k in r["routes"]})},
    }


def axes_lines(x):
    hooks = x["tasks_measured_by_hooks"]
    def m(tasks, events):
        return "%d/%d tasks (%d events)" % (tasks, hooks, events) if hooks else "not measured (run before the observer)"
    return [
        "| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |", "|---|---|",
        "| Real mouse (injected events or cursor moved) | %s |" % m(x["mouse_tasks"], x["mouse_events"]),
        "| Keys injected in the session | %s |" % m(x["keyboard_tasks"], x["key_events"]),
        "| Another window held in front | %s |" % m(x["foreground_tasks"], x["foreground_held"]),
        "| Steps NexusWindows ran with real input (its own report) | %d steps in %d/%d tasks; %d steps in the background |" % (
            x["real_input_steps"], x["real_input_tasks"], x["tasks"], x["background_steps"]),
        "| False successes (done, evaluator 0) | %d/%d (right after a NexusWindows ✓: %d) |" % (
            x["false_successes"], x["tasks"], x.get("false_successes_after_check", 0)),
        "| Finished « blocked » (no background route left) | %d/%d |" % (x.get("blocked", 0), x["tasks"]),
        "| During launch (counted apart: the opened app takes the foreground as it starts) | %s |" % (
            "%d calls; window held in front %d times in %d tasks; mouse %d, keys %d events" % (
                x.get("launch_calls", 0), x.get("launch_foreground_held", 0), x.get("launch_foreground_tasks", 0),
                x.get("launch_mouse_events", 0), x.get("launch_key_events", 0)) if hooks else "not measured"),
        "| Routes reported | %s |" % ", ".join("%s %d" % (k, v) for k, v in x["routes"].items()),
    ]


# What this run's setup controller really held (read from the client, not assumed): the bench's changes to the arena's
# setup, each with its reason, so that a score is read against the published ones knowing how its VM was prepared.
DEVIATIONS = [
    ("timeout=180", "Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run)."),
    ("--user-data-dir=", "Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default "
                         "folder: the arena's Chrome tasks found no debugging port); the same files through a junction."),
    ("--no-first-run", "Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's "
                       "window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026)."),
    ("the debugging port answers before Playwright", "The tabs setups wait for the browser's debugging port before "
                                                      "connecting (it answered 502 for a few seconds after launch)."),
]


def protocol_deviations(client_dir):
    path = os.path.join(client_dir, "desktop_env", "controllers", "setup.py")
    if not os.path.exists(path):
        return []
    with open(path, encoding="utf-8") as f:
        source = f.read()
    return [text for marker, text in DEVIATIONS if marker in source]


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
    planned = {k: v for k, v in planned.items() if not k.startswith("_")}
    # nexus-claude runs with observation "screenshot", the control run (navi-claude) with the arena's "a11y_tree".
    bases = [os.path.join(a.result_dir, "pyautogui", o, a.model, "0") for o in ("screenshot", "a11y_tree")]
    base = next((b for b in bases if os.path.isdir(b)), bases[0])
    if not os.path.isdir(base) and os.path.isdir(os.path.join(a.result_dir, "tasks")):
        base = os.path.join(a.result_dir, "tasks")  # a run copied into the repository by waa.ps1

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
            finish_status = None
            intrusion = None
            routes = {}
            last_steps = None
            done_after_check = False
            transcript = os.path.join(folder, "nexus-transcript.jsonl")
            if os.path.exists(transcript):
                with open(transcript, encoding="utf-8") as f:
                    for line in f:
                        record = json.loads(line)
                        actions = record.get("actions") or []
                        if actions:
                            finish = actions[0]
                        last_steps = _act_steps(record.get("results") or []) or last_steps
                        if (record.get("logs") or {}).get("finish"):
                            finish_status = record["logs"]["finish"]
                            done_after_check = finish_status == "done" and any(st.get("mark") == "\u2713" for st in (last_steps or []))
                        if "task_intrusion" in record:
                            intrusion = record["task_intrusion"]
                        for technique, n in (record.get("logs", {}).get("routes") or _routes(record.get("results") or [])).items():
                            routes[technique] = routes.get(technique, 0) + n
            t = by_task.get(example_id, {})
            seconds = None
            if t:
                seconds = (datetime.datetime.fromisoformat(t["last"]) - datetime.datetime.fromisoformat(t["first"])).total_seconds()
            rows.append({"domain": domain, "task": example_id, "score": score, "finish": finish,
                         "cost_usd": round(t.get("cost", 0.0), 4), "model_calls": t.get("calls", 0),
                         "agent_seconds": seconds, "rehearsal": example_id in rehearsal_ids,
                         "intrusion": intrusion,
                         "real_input_steps": sum(n for k, n in routes.items() if k.startswith("physical")),
                         "background_steps": sum(n for k, n in routes.items() if k.startswith("background")),
                         "routes": routes,
                         # The agent said done; the arena's evaluator said failure.
                         "finish_status": finish_status, "done_after_check": done_after_check,
                         "false_success": (finish_status == "done" if finish_status else finish == "DONE") and score is not None and score == 0})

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
        "domains": domains, "axes": axes(done), "tasks": rows,
    }
    restarts = {}
    supervise_log = os.path.join(a.result_dir, "supervise.jsonl")
    if os.path.exists(supervise_log):
        with open(supervise_log, encoding="utf-8") as f:
            for line in f:
                event = json.loads(line).get("event")
                restarts[event] = restarts.get(event, 0) + 1
    summary["supervise"] = restarts
    summary["protocol_deviations"] = protocol_deviations(a.client_dir)
    # Why the run ended before its last task, if it did (nexus_claude/run_stop.py): budget, stop or api.
    stop_path = os.path.join(a.result_dir, "run-stop.json")
    summary["stopped"] = load_json(stop_path) if os.path.exists(stop_path) else None
    with open(os.path.join(a.result_dir, "summary.json"), "w", encoding="utf-8") as f:
        json.dump(summary, f, indent=1)
    if os.environ.get("NEXUS_WAA_AGENT") == "navi-claude":
        agent, mode = "navi-claude (control: the arena's Navi agent, real mouse and keyboard, no NexusWindows)", "reference"
    else:
        agent = "nexus-claude"
        mode = "strict background" if os.environ.get("NEXUS_WAA_STRICT") == "1" else "normal (background first)"
    summary["mode"] = mode
    summary["agent"] = agent
    lines = ["# %s on WindowsAgentArena: %s, %s mode" % (agent, a.model, mode), "",
             "Evaluated %d/%d tasks; score %.1f (%.1f %%); without the rehearsal tasks %.1f/%d." % (
                 len(done), len(rows), score, 100 * score / len(done) if done else 0,
                 summary["score_without_rehearsal_tasks"], len(held_out)),
             "Cost %.2f $ (mean %.3f $/task, median %.3f $), projection for 154 tasks: %.0f $." % (
                 total_cost, mean_cost, summary["cost_per_task_median_usd"], summary["cost_projection_154_usd"]),
             ("Stopped before its last task: %s (%s)." % (summary["stopped"].get("reason"), summary["stopped"].get("message"))
              if summary["stopped"] else "Not stopped early (no budget, stop or API refusal)."),
             "Client stalls restarted by supervise.py: %d (tasks retried from setup: %d, scored 0 after a second stall: %d)." % (
                 restarts.get("stall", 0), restarts.get("retry from setup", 0), restarts.get("scored 0 after a second stall", 0)),
             ""] + ["Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent "
                    "of this bench, control included):"] + ["- " + d for d in summary["protocol_deviations"]] + [
             ""] + axes_lines(summary["axes"]) + [
             "", "| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |",
             "|---|---|---|---|---|---|---|---|---|---|---|---|"]
    for r in rows:
        i = r["intrusion"] if r["intrusion"] and r["intrusion"].get("measured") else None
        lines.append("| %s | %s%s | %s | %s | %d | %.3f | %s | %s | %s | %s | %d | %d |" % (
            r["domain"], r["task"], " (rehearsal)" if r["rehearsal"] else "",
            "-" if r["score"] is None else "%g" % r["score"], (r["finish"] or "-") + (" (false success)" if r["false_success"] else ""),
            r["model_calls"], r["cost_usd"],
            "-" if r["agent_seconds"] is None else "%.0f" % r["agent_seconds"],
            i["injectedMouseEvents"] if i else "n/m", i["injectedKeyEvents"] if i else "n/m", i["foregroundHeld"] if i else "n/m",
            r["real_input_steps"], r["background_steps"]))
    with open(os.path.join(a.result_dir, "summary.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines[:4]))


if __name__ == "__main__":
    main()
