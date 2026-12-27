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
  `NexusWindows.exe --mcp --agent claude` (the published release pinned in `waa.ps1`, checked by SHA-256), one MCP session per task.
- `patch_run.py`: two insertions in `run.py` (the agent choice, and naming the task for the agent's ledger).
- `waa.ps1`: the single command (WSL 2 + Docker + KVM, golden image, run, summary).
- `supervise.py`: the arena client sends its requests without timeouts, and one never answered stopped r5 for good.
  With no new result file for 1200 s (the arena's own `time_limit`), run.py is restarted; its resume runs the stalled
  task again from its setup, once; a second stall scores it 0. Every restart is in `supervise.jsonl` and the summary.
- `scrub_results.ps1`: the VM reaches the Internet through this PC, so a page can show where the PC is (Edge's weather);
  before results are kept, gitleaks (the publication guard's own rules) finds such data and the transcript records
  holding it lose their screen text; scores, costs and the 3 axes are untouched.
- `bench/Compare/Watch.cs`: `NexusCompare watch`, the bench's Observer served over TCP for the 3 axes.

## Honesty rules

- No task-specific code, prompt or rule: the system prompt and tools are the same for all tasks.
- The agent was developed on 12 rehearsal tasks only (`rehearsal.json`: one per domain, drawn with a fixed seed).
  `summarize.py` reports the full score with and without them.
- That holds for the agent (its loop and prompt), not for the product: general defects of NexusWindows were also fixed after
  the full runs of December 2026 on the same 154 tasks (`results/full-*`), so the full score of a later release is not a
  held-out score. A gain over December cannot be credited to the product alone either: the model changed as well.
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

Model `claude-opus-5-6` (4 $ / 20 $ per million tokens, cache reads 0.20 $), adaptive thinking, effort `medium`, for the
runs of 7 January 2027; every run before that used `claude-opus-5-5` at the same prices, and its ledger counted cache
reads at 0.40 $: the full runs cost about 41 $ (normal) and 45 $ (strict), not 48 $ and 54 $. Rehearsals on the 12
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

Effort `high` did not help on this set; `medium` stays.

### Strict background mode (since 16/12/2026, NexusWindows 3.20.12)

Julien's rule for the official pass: the agent never uses the real mouse, keyboard or foreground. The prompt says so
and the harness enforces it: `foreground`, `interaction` and `fallback` are removed from every call, every act step is
sent with `fallback:false` (which also turns off NexusWindows' brief foreground key), the window tool's `front` is
refused. When no background route is left, the agent finishes « blocked » (evaluated as it is, never counted as a
success claim). The observer measures every tool call apart; `launch` is counted separately (the app it opens comes
in front as it starts).

| Run | NexusWindows | Score | Real mouse | Keys injected | Window held in front (launch apart) | False successes | Cost |
|---|---|---|---|---|---|---|---|
| r6 | 3.20.12 (A1–A7) | 6.1/12 | 1 task, 4 events | 0 | 3 tasks, 7 times | 0 | 3.90 $ |
| r7 | + stale-look answer, Enter in front when idle | 7.1/12 | 1 task, 4 events | 0 | 3 tasks, 8 times | 0 | 3.64 $ |
| r8 | + batch ending with a wait (final 3.20.12) | 5.1/12 | 0 | 0 | 4 tasks, 10 times | 0 | 4.07 $ |
| r20 (Opus 5.6) | 3.23.8 | 8.9/12 | 1 task, 125 events | 0 | 2 tasks, 6 times | 1 | 3.60 $ |
| r21 (Opus 5.6) | 3.24.0 before its release: search suggestions, Paint's arrow keys | 10.9/12 | 1 task, 2 events | 0 | 2 tasks, 6 times | 1 | 3.84 $ |

No window was brought in front by real input or by NexusWindows activating it: after a background gesture, the
applications activated their own windows (Chrome's new window once its intro page closed, LibreOffice's « Confirm
File Format » box after a posted click on Save, then its document again), or the desktop took the foreground when
Clock closed itself. They are counted here all the same. The 4 mouse events of r6 and r7
came during Paint's drawing steps. What still blocks in strict mode, by cause: [failures.md](failures.md#strict-background-mode-rehearsals-r6-to-r8). About 0.25 $ and one minute per task: about 40 $ and
2.5 hours for the 154 tasks. Sonnet 5.5 would halve the cost, but the full pass already fits five times in the credit,
so the stronger model is kept.

## Commands

```powershell
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode prepare     # once, about an hour
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode rehearsal -KeyFile <file>      # the file that holds the Anthropic API key
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode full -KeyFile <file>           # the 154 tasks
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode full -Strict -KeyFile <file>   # never the real mouse, keyboard or foreground
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode full -Control -KeyFile <file>  # the arena's Navi agent, same model, no NexusWindows
# several runs in a row, detached (no window, survives the app that starts it), resumable with the same command:
pwsh -NoProfile -File bench\waa-agent\waa-chain.ps1 -Start -KeyFile <file> -Runs 'full-normal|-Mode full -BudgetUsd 70','full-strict|-Mode full -Strict -BudgetUsd 70'
# without a model (no API call): replay a recorded run on another engine, or drive the arena's VM by script
pwsh -NoProfile -File bench\waa-agent\waa.ps1 -Mode tasks -Tasks <domain/id,...> -Replay <results folder> -NexusZip <zip>
python3 bench/waa-agent/replay_compare.py <reference results> <replay results>
pwsh -NoProfile -File bench\waa-agent\lab.ps1 -Action start -NexusZip <zip>   # then -Action run -Script <exp.py>, -Action stop
```

`lab.ps1` starts the arena's VM alone (a fresh copy of the golden image, its apps, NexusWindows and its bridge) and runs
Python experiments in the container (`lab_call.py`: NexusWindows calls through the bridge, the arena server's `/setup`
routes); `-Action engine` swaps the engine in the same VM. A replay is faithful only where the recorded gestures meet
the same state again: LibreOffice's 43 tasks replay to the recorded scores (one task, Calc 01b269ae, scored 1 then 0
in two replays with the same engine), VS Code and Chrome do not (live pages,
timing): there a change is judged against a replay of the same tasks with the released engine, never against the
recording.

A run in a terminal needs that terminal open: it holds the WSL session that keeps the arena container alive (closed,
the run stops; the same command with the same `-Run` resumes it, from a fresh copy of the golden image). `waa-chain.ps1`
runs detached through WMI and logs to `~\.nexus\waa\chain.log`. The VM can be watched at http://127.0.0.1:8006
while it runs. Results land in `bench\waa-agent\results\<run>\`
(`summary.md`, `summary.json`, the ledger, and per task `result.txt` and `nexus-transcript.jsonl`).
