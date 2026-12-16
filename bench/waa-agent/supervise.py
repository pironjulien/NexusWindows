"""Runs the arena client (run.py) and restarts it if it stops making progress.

The arena client sends its requests to the VM's server without timeouts: one request that never gets an answer stops
the run for good (16/12/2026, rehearsal r5: the evaluator's first postconfig request to /setup/open_file never came
back, the server answered every other request). The arena's own settings.json gives a task 1200 s (time_limit, read
but not enforced by run.py). With no new file in the result folder for that long, run.py is stopped and started
again: its own resume (get_unfinished) clears the task that has no result.txt and runs it again from its setup. A task
is retried at most once; after that it is recorded with score 0 (result.txt), and every restart is listed in
supervise.jsonl for the summary.

    python supervise.py --result-dir /results -- python run.py ...
"""
import argparse
import datetime
import json
import os
import subprocess
import sys
import time


def newest_mtime(folder):
    newest = 0.0
    for root, _, files in os.walk(folder):
        for name in files:
            try:
                newest = max(newest, os.path.getmtime(os.path.join(root, name)))
            except OSError:
                pass
    return newest


def unfinished_task_dirs(folder):
    out = []
    for root, dirs, files in os.walk(folder):
        if "traj.jsonl" in files and "result.txt" not in files:
            out.append(root)
    return out


def log(result_dir, record):
    record["time"] = datetime.datetime.now().isoformat(timespec="seconds")
    with open(os.path.join(result_dir, "supervise.jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps(record) + "\n")
    print("[nexus] supervise: %s" % json.dumps(record), flush=True)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--result-dir", required=True)
    p.add_argument("--stall-seconds", type=int, default=1200)
    p.add_argument("command", nargs=argparse.REMAINDER)
    a = p.parse_args()
    command = a.command[1:] if a.command and a.command[0] == "--" else a.command
    retried = set()
    while True:
        child = subprocess.Popen(command)
        last = max(newest_mtime(a.result_dir), time.time())
        while child.poll() is None:
            time.sleep(15)
            last = max(last, newest_mtime(a.result_dir))
            if time.time() - last > a.stall_seconds:
                stuck = unfinished_task_dirs(a.result_dir)
                log(a.result_dir, {"event": "stall", "seconds": int(time.time() - last), "tasks": stuck})
                child.terminate()
                try:
                    child.wait(30)
                except subprocess.TimeoutExpired:
                    child.kill()
                    child.wait()
                for task in stuck:
                    if task in retried:
                        # Second stall on the same task: recorded as failed, not run a third time.
                        with open(os.path.join(task, "result.txt"), "w", encoding="utf-8") as f:
                            f.write("0\n")
                        log(a.result_dir, {"event": "scored 0 after a second stall", "task": task})
                    else:
                        retried.add(task)
                        log(a.result_dir, {"event": "retry from setup", "task": task})
                break
        else:
            sys.exit(child.returncode)


if __name__ == "__main__":
    main()
