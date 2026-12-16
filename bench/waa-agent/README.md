# WindowsAgentArena with Claude + NexusWindows

A complete agent on Microsoft's [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena) (WAA): Claude,
through the Messages API, drives the arena's Windows 11 VM with the NexusWindows tools only. Where the rest of
`bench/` proves the hands (scripted steps, `-Suite waa`), this measures the agent: the model chooses every call.

## What is official and what is ours

Official, unchanged (pinned commit `eb220c4` of the arena, image `windowsarena/winarena`):

- the 154 tasks of `test_all.json`, their setup configs and evaluators, `normal` difficulty;
- the arena's golden image (unattended Windows 11 Enterprise evaluation, the arena's apps and server), the VM size
  (8 GB, 8 cores) and the container (QEMU/KVM);
- the client loop `run.py` / `lib_run_single.py`: `max_steps` 15, reset between tasks, DONE/FAIL semantics
  (infeasible tasks pass only when the agent ends with FAIL), scores from `result.txt`.

Ours:

- `nexus_claude/agent.py`, the agent. One arena step is one Messages API call; the tool calls of that response run
  before the step returns. Tools: the NexusWindows MCP tools `windows`, `look`, `act`, `launch`, `window`,
  `clipboard`, plus `finish` (done or infeasible). No pyautogui, shell or file access; the arena's screenshot and
  accessibility tree are not used. The first step gets the `windows` list as its observation.
- `vm/nwbridge.py`, started in the VM by `deploy_vm.py` through the arena server's own setup endpoints: a TCP relay to
  `NexusWindows.exe --mcp --agent claude` (the published release, checked by SHA-256), one MCP session per task.
- `patch_run.py`: two insertions in `run.py` (the agent choice, and naming the task for the agent's ledger).
- `waa.ps1`: the single command (WSL 2 + Docker + KVM, golden image, run, summary).
- `supervise.py`: the arena client sends its requests without timeouts, and one never answered stopped r5 for good.
  With no new result file for 1200 s (the arena's own `time_limit`), run.py is restarted; its resume runs the stalled
  task again from its setup, once; a second stall scores it 0. Every restart is in `supervise.jsonl` and the summary.
- `bench/Compare/Watch.cs`: `NexusCompare watch`, the bench's Observer served over TCP for the 3 axes.

## Honesty rules

- No task-specific code, prompt or rule: the system prompt and tools are the same for all tasks.
- The agent was developed on 12 rehearsal tasks only (`rehearsal.json`: one per domain, drawn with a fixed seed).
  `summarize.py` reports the full score with and without them.
- One pass, every task, no retries chosen by result, no best-of-n.

## Cost

Every call is priced from its usage (input, cache writes and reads, output) into `cost-ledger.jsonl`; before a call,
the run stops if the ledger plus the dearest possible call would pass `-BudgetUsd` (default 15 $ for rehearsals,
95 $ for the full run). A resumed run keeps its ledger.

## Environment fixes (December 2026)

The arena's image dates from 2024; three things in it broke since, each fixed without changing an app version:

- LibreOffice 24.8.2's three download mirrors return 404: the same release comes from The Document Foundation's
  archive (prepare mounts a corrected `/oem/tools_config.json`).
- pywinauto pulls the latest pywin32, whose 312 wheel no longer ships `mfc140u.dll`: `win32ui` fails to load and the
  arena server never starts. `pywin32==306` (the release of the arena's time) is pinned after the server's requirements.
- LibreOffice's MAR online updater installs a newer release over itself at its first start, in the middle of the
  first Calc/Writer tasks (measured: locked files, tasks without their document). `deploy_vm.py` turns both update
  paths off through LibreOffice's own policy keys before the first task.

## Model and rehearsals

Model `claude-opus-5-5` (4 $ / 20 $ per million tokens), adaptive thinking, effort `medium`. Rehearsals on the 12
tasks of `rehearsal.json` (results in `results/`):

| Run | Change | Score | Cost |
|---|---|---|---|
| r1, medium | first prompt; LibreOffice updating itself during the run | 6.9/12 | 3.23 $ |
| r2, medium | LibreOffice update off; prompt: commit then read back before finish | 9/12 | 2.69 $ |
| r3, medium | prompt: windows without UI Automation fields (image clicks, key-by-key text) | 9/12 | 3.10 $ |
| r4, high | same as r3, effort high | 7.1/12 | 3.28 $ |
| r5, medium | same as r3, with the bench observer and supervise.py | 7.9/12 | 2.91 $ |

The 3 axes of r5, measured by the scripted bench's own Observer (`bench/Compare`, `NexusCompare watch` in the VM:
low-level hooks for injected mouse and key events, foreground and cursor sampled every 2 ms) around each step's tool
calls: real mouse in 2/12 tasks (21 events), keys injected in 7/12 (68 events), another window held in front in 9/12
(32 times, launches included), false successes 2/12. NexusWindows' own route reports: 23 steps through real input,
67 in the background. The prompt allows the foreground route in this disposable VM, so the agent takes it when a
background step is refused. Every summary.md carries this table; r1–r4 ran before the observer and show only the
route reports and false successes. Causes of every rehearsal failure, and the NexusWindows changes they call for:
[failures.md](failures.md).

Effort `high` did not help on this set; `medium` stays. About 0.25 $ and one minute per task: about 40 $ and
2.5 hours for the 154 tasks. Sonnet 5.5 would halve the cost, but the full pass already fits five times in the credit,
so the stronger model is kept.

## Commands

```powershell
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode prepare     # once, about an hour
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode rehearsal
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode full        # the 154 tasks
```

Keep the PowerShell window open during a run: it holds the WSL session that keeps the arena container alive (closed,
the run stops; the same command with the same `-Run` resumes it). The VM can be watched at http://127.0.0.1:8006
while it runs. Results land in `bench\waa-agent\results\<run>\`
(`summary.md`, `summary.json`, the ledger, and per task `result.txt` and `nexus-transcript.jsonl`).
