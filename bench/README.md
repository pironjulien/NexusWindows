# NexusCompare: NexusWindows, Cua Driver and Windows-MCP on the same tasks

A reproducible bench that drives three Windows desktop-control MCP servers through the same tasks, in a disposable
Windows Sandbox, and measures what each one really does to the apps and to the person's mouse, keyboard and
foreground.

| Tool | Version | Started as |
|---|---|---|
| [NexusWindows](https://github.com/pironjulien/NexusWindows) | 3.20.0 (`NexusWindows-win-x64.zip` of the release); later versions, up to 3.23.4, measured from the package built locally, 3.25.0 from its release (`-NexusZip`, SHA-256 in `local-nexuswindows.json`) | `engine\NexusWindows.exe --mcp --agent claude` |
| [Cua Driver](https://github.com/trycua/cua) (cua-driver-rs) | 0.76.3 (`cua-driver-rs-0.76.3-windows-x86_64-binary.zip`, 16/12/2026; 0.73.7 before) | `cua-driver.exe mcp` |
| [Windows-MCP](https://github.com/CursorTouch/Windows-MCP) | 0.9.1 (PyPI, Python 3.14.8, dependencies locked in `windows-mcp.lock`, resolved as of 16/12/2026) | `python -I -m windows_mcp serve` |

Exact URLs and SHA-256 of every download are in [`versions.json`](versions.json); `run.ps1` refuses a file that does
not match. (Windows-MCP's MCP handshake reports the version of FastMCP, 4.2.10 since 16/12/2026, not of the package.)

Competitors at their latest versions, 16/12/2026, each alone in its own sandbox:
[Cua Driver 0.76.3](results/2026-12-16-compare-cua-0.76.3/summary.md) (55/60, 0 mouse, 10 key, 20 foreground, 25
truly held, median 532 ms; 0.73.7: 50/60) and [Windows-MCP 0.9.1](results/2026-12-16-compare-windows-mcp-0.9.1/summary.md)
(51/60, 3 false successes, 55 mouse, 15 key, 56 foreground, 55 truly held, median 1309 ms; 55/60 before, Settings
now 0/5: its `App` switch fails to bring Settings forward); WindowsAgentArena below.

Latest NexusWindows run: [`results/2026-12-27-nexuswindows-3.25.0/summary.md`](results/2026-12-27-nexuswindows-3.25.0/summary.md)
(the release of 3.25.0: 60/60, 0 mouse, 0 key, 0 foreground, median 279 ms, 20 uncertain claims against 0 false success;
[WindowsAgentArena](results/2026-12-27-waa-nexuswindows-3.25.0-start-user/summary.md), the user typing first: 90/105, Edge
apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held. The 15 Edge trials now count foreground events: since 3.25.0 a first
input to a Chromium window goes under Windows' own foreground lock, and the user's window never lost activation).
Before it, [`results/2026-12-22-nexuswindows-3.23.4/summary.md`](results/2026-12-22-nexuswindows-3.23.4/summary.md)
(3.23.4, after a change in how WPF submenus open: 60/60, 0 mouse, 0 key, 0 foreground, median 296 ms, 20 uncertain claims
against 0 false success). Before it, the gate of 3.23.2:
[`results/2026-12-22-nexuswindows-3.23.2/summary.md`](results/2026-12-22-nexuswindows-3.23.2/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 296 ms, 20 uncertain claims against 0 false
success; [WindowsAgentArena](results/2026-12-22-waa-nexuswindows-3.23.2-start-user/summary.md), the user typing first:
90/105, Edge apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held). Before it, the gate of 3.23.1:
[`results/2026-12-22-nexuswindows-3.23.1/summary.md`](results/2026-12-22-nexuswindows-3.23.1/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 318 ms, 20
uncertain claims against 0 false success; [WindowsAgentArena](results/2026-12-22-waa-nexuswindows-3.23.1-start-user/summary.md),
the user typing first: 90/105, Edge apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held). Before it, the gate of 3.23.0:
[`results/2026-12-22-nexuswindows-3.23.0/summary.md`](results/2026-12-22-nexuswindows-3.23.0/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 287 ms, 20 uncertain claims against 0 false
success; [WindowsAgentArena](results/2026-12-22-waa-nexuswindows-3.23.0-start-user/summary.md), the user typing first:
90/105, Edge apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held). Before it, the gate of 3.22.0:
[`results/2026-12-21-nexuswindows-3.22.0/summary.md`](results/2026-12-21-nexuswindows-3.22.0/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 285 ms, 20 uncertain claims against 0 false
success; the WPF menu takes 534 ms, 283 before: an unproved gesture that changes nothing listed now joins an image, slow
to capture in a sandbox without a GPU, about 150 ms in all on a PC, as before;
[WindowsAgentArena](results/2026-12-21-waa-nexuswindows-3.22.0-start-user/summary.md), the user typing first: 90/105, Edge
apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held). Before it, the gate of 3.21.0:
[`results/2026-12-21-nexuswindows-3.21.0/summary.md`](results/2026-12-21-nexuswindows-3.21.0/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 268 ms, 20 uncertain claims against 0 false
success; [WindowsAgentArena](results/2026-12-21-waa-nexuswindows-3.21.0-start-user/summary.md), the user typing first:
90/105, Edge apart 90/90, 0 false success, 0 mouse, 0 key, 0 truly held). Before it, the gate of 3.20.23:
[`results/2026-12-20-nexuswindows-3.20.23/summary.md`](results/2026-12-20-nexuswindows-3.20.23/summary.md)
(60/60, 0 mouse, 0 key, 0 foreground, median 291 ms, 20 uncertain claims against 0 false
success; its change only reaches Chrome's own toolbar buttons and the pop-ups a Chromium browser window owns, so
WindowsAgentArena was not run again). Before it, the gate of 3.20.22:
[`results/2026-12-19-nexuswindows-3.20.22/summary.md`](results/2026-12-19-nexuswindows-3.20.22/summary.md) (60/60, 289 ms).
Before it, [`results/2026-12-19-nexuswindows-3.20.21/summary.md`](results/2026-12-19-nexuswindows-3.20.21/summary.md)
(the release gate of 3.20.21: 60/60, 0 mouse, 0 key, 0 foreground, median 287 ms, 20 uncertain claims against 0 false
success; WindowsAgentArena [both](results/2026-12-19-waa-nexuswindows-3.20.21-start-nexus/summary.md)
[start modes](results/2026-12-19-waa-nexuswindows-3.20.21-start-user/summary.md): 90/105, Edge apart 90/90, 0 false success,
0 mouse, 0 key, 0 truly held). Before it, the gate of 3.20.20:
[`results/2026-12-18-nexuswindows-3.20.20/summary.md`](results/2026-12-18-nexuswindows-3.20.20/summary.md) (60/60, 274 ms). Before it, the gate of 3.20.19:
[`results/2026-12-18-nexuswindows-3.20.19/summary.md`](results/2026-12-18-nexuswindows-3.20.19/summary.md) (60/60, 293 ms). Before it, the gate of 3.20.18:
[`results/2026-12-18-nexuswindows-3.20.18/summary.md`](results/2026-12-18-nexuswindows-3.20.18/summary.md) (60/60, 295 ms). Before it, the gate of 3.20.17:
[`results/2026-12-18-nexuswindows-3.20.17/summary.md`](results/2026-12-18-nexuswindows-3.20.17/summary.md) (60/60, 267 ms). Before it, the gate of 3.20.16:
[`results/2026-12-18-nexuswindows-3.20.16/summary.md`](results/2026-12-18-nexuswindows-3.20.16/summary.md) (60/60, 291 ms). Before it, the gate of 3.20.15:
[`results/2026-12-18-nexuswindows-3.20.15/summary.md`](results/2026-12-18-nexuswindows-3.20.15/summary.md) (60/60, 310 ms). Before it, the gate of 3.20.14:
[`results/2026-12-18-nexuswindows-3.20.14/summary.md`](results/2026-12-18-nexuswindows-3.20.14/summary.md) (60/60, 286 ms). Before it, the gate of 3.20.13:
[`results/2026-12-17-nexuswindows-3.20.13/summary.md`](results/2026-12-17-nexuswindows-3.20.13/summary.md) (60/60, 294 ms). Before it, the gate of 3.20.12:
[`results/2026-12-16-nexuswindows-3.20.12/summary.md`](results/2026-12-16-nexuswindows-3.20.12/summary.md) (60/60, 308 ms). Before it,
[`results/2026-12-16-nexuswindows-3.20.11/summary.md`](results/2026-12-16-nexuswindows-3.20.11/summary.md)
(NexusWindows alone, the release gate of 3.20.11: 60/60, 0 mouse, 0 key, 0 foreground, median 291 ms on a busier
afternoon; Notepad's type and save 647 ms; WPF check box, list and menu 305, 314 and 318 ms; Cua Driver 0.76.3 on the
same tasks that afternoon: [650, 483, 318 and 1099 ms](results/2026-12-16-compare-cua-0.76.3-afternoon/summary.md);
raw trials in `results.json`; [3.20.10](results/2026-12-16-nexuswindows-3.20.10/summary.md): 271 ms in the morning,
WPF 279, 291 and 289 ms against 372, 467 and 302 ms for Cua Driver, Notepad 1442 ms against 1387 ms;
[3.20.9](results/2026-12-15-nexuswindows-3.20.9/summary.md): 421 ms, WPF 429, 488 and 442 ms; [3.20.8](results/2026-12-15-nexuswindows-3.20.8/summary.md): 424 ms, [3.20.7](results/2026-12-15-nexuswindows-3.20.7-guard/summary.md): 411 ms, [3.20.6](results/2026-12-15-nexuswindows-3.20.6/summary.md): 420 ms, [3.20.4](results/2026-12-14-nexuswindows-3.20.4/summary.md): 423 ms, [3.20.3](results/2026-12-14-nexuswindows-3.20.3/summary.md): 427 ms). It is the first with the user's window in a process of its own (see
[WindowsAgentArena tasks](#windowsagentarena-tasks)); 3.20.2 on that same bench:
[424 ms](results/2026-12-14-nexuswindows-3.20.2-before-3.20.3/summary.md). Earlier runs are kept:
[3.20.2](results/2026-12-14-nexuswindows-3.20.2/summary.md) (gate, 406 ms), [3.20.1](results/2026-12-14-nexuswindows-3.20.1/summary.md) (gate), [3.20.0](results/2026-12-14-nexuswindows-3.20.0/summary.md) (the three tools), [3.19.1](results/2026-12-14-nexuswindows-3.19.1/summary.md),
[3.19.0](results/2026-12-14-nexuswindows-3.19.0/summary.md), [3.18.16](results/2026-12-13-nexuswindows-3.18.16/summary.md),
and the first one, [3.18.13](results/2026-12-13-nexuswindows-3.18.13/summary.md), whose Notepad failure and
unconfirmed menus led to 3.18.16. Other suites (below): [elevated windows](results/2026-12-14-elevated/) (before with
3.18.16, after with 3.19.0), [Windows pages](results/2026-12-14-pages/), the [pen probe](results/2026-12-14-pen/pen.json),
the [virtual desktop probe](results/2026-12-14-vdesk/vdesk.json), [Chromium UIA versus OCR](results/2026-12-14-chromium/chromium.json)
the [WindowsAgentArena tasks](#windowsagentarena-tasks) ([3.20.4](results/2026-12-14-waa-nexuswindows-3.20.4/summary.md), [the three tools](results/2026-12-14-waa-nexuswindows-3.20.3/summary.md))
the [Edge accessibility probe](results/2026-12-14-edgea11y/edgea11y.json) and the [foreground probe](results/2026-12-14-fgprobe/fgprobe.json).

## Method

- **The tools, not models.** A deterministic driver (`Compare/`, C#) calls each MCP server directly. No language model
  chooses anything, so the comparison is between tools. Each tool is used the way its own tool descriptions tell an
  agent to use it (see "Adapters").
- **The person's desktop is never touched.** Everything runs in a fresh Windows Sandbox with no network and no shared
  clipboard. The sandbox's own window is opened on a separate, invisible desktop of the host session, so the person
  using the PC keeps their mouse, keyboard and foreground; `run.ps1` samples the host's foreground every 250 ms during
  the run and records in `host.json` whether a sandbox window ever came in front.
- **A "user" window holds the foreground.** Inside the sandbox, a maximized window stands for the person's own work.
  Before every trial it takes the foreground back, the target app is placed under it (covered) or minimized, and the
  cursor is parked at a fixed point. Trials where the target was not covered (or minimized) at the start are marked
  invalid and left out of the counts.
- **The app is the judge.** Each trial is judged from the app itself, never from the tool's answer: the lab apps'
  event logs and controls, the saved Notepad file, the Calculator display read by UI Automation, the registry value
  the Settings toggle writes. Clicks and menu commands must arrive exactly once (the judge keeps listening 0.8 s for a
  duplicate).
- **Intrusion is measured, not declared.** During each trial an independent observer records:
  injected mouse and keyboard events (low-level hooks, `LLMHF_INJECTED` / `LLKHF_INJECTED`), the real cursor sampled
  every 2 ms against its parked point, every foreground change (`EVENT_SYSTEM_FOREGROUND`), and whether the user
  window is still in front at the end.
- **What the tool claims** is recorded too: *verified* (the tool read the effect back), *done* (sent, no read-back),
  *uncertain*, or *failed*. A **false success** is a claim of verified or done with no real effect.
- **Time and calls**: from the first MCP call of the trial to the last answer, and the number of `tools/call` made.
  Reported as median with the 25th–75th percentile and min–max.
- **Fair order**: several rounds; the order of the tools rotates every round and task.
- **Smart App Control off in the guest only**: the sandbox inherits the host's Smart App Control, whose cloud
  reputation verdict once blocked Python; `guest.ps1` turns it off inside the disposable guest, for the three tools
  alike. The host is never changed.
- **Bounded load**: the bench and everything it starts run in a job object capped at half of the processors.

## Tasks

| Task | What is asked |
|---|---|
| `wpf-text`, `win32-text` | Type a value into the Name field of a covered window |
| `wpf-check`, `win32-check` | Tick the Option check box of a covered window |
| `wpf-list`, `win32-list` | Select "Bravo" in the Items list of a covered window |
| `wpf-menu`, `win32-menu` | Run File > Action from the menu bar of a covered window |
| `wpf-minimized-click`, `win32-minimized-click` | Click Validate in a minimized window |
| `notepad-type-save` | Append text to a covered Notepad document and save it (Ctrl+S) |
| `calculator-add` | Compute 12 + 30 in a covered Calculator |
| `settings-toggle` | Flip "Always show scrollbars" in a covered Settings page |

The two lab apps (`Compare/Lab.cs`) are a pure Win32 window (standard USER32 controls) and a WPF window with the same
controls. Windows Sandbox ships no Notepad: `run.ps1` lends the host's classic Notepad (a Windows optional feature)
with its language resources. It has no Calculator either, and a Store package cannot be installed there offline
(its framework packages refuse registration from a folder), so `calculator-add` is reported as not measured unless
the sandbox image has Calculator.

## Adapters

- **NexusWindows**: `look` the window (by id, never brought forward), then one `act` with the task's steps by visible
  name (`setValue`, `check`, `select`, `menu`, `click`, `typeText` + `key`; from 3.20.0 the Ctrl+S carries
  `expect:{file}`, the saved document). Claim from the engine's per-step marks.
- **Cua Driver**: `get_window_state` of the target (pid + window id), then one action per element token with its
  default background delivery (`set_value`, `click`, `invoke_menu`, `type_text`, `hotkey`). Check boxes and toggles
  are clicked only when their state differs.
- **Windows-MCP**: it acts on what is on screen, so the agent first brings the window forward (`App` mode `switch`),
  reads it (`Snapshot`: labelled elements with coordinates), then `Click` / `Type` / `Shortcut` on those labels.
  Its consent countdown is set to 0 (`consent_countdown_seconds`, default 10 s: a dialog a person would answer before
  each control period), which only makes it faster.

No tool is allowed its shell, PowerShell, registry or file tools: the bench compares desktop control.

## Other suites

`run.ps1 -Suite <name>` runs the same sandbox, scene and observer on other questions (results in
`results/<date>-<suite>/`):

| Suite | Question | Judge |
|---|---|---|
| `elevated` | Can NexusWindows drive windows above its own integrity level (an administrator tool on a PC with UAC)? | The same tasks and judges as the comparison, with the engine started at **medium** integrity while every app of the guest runs elevated (Windows Sandbox signs its user in with UAC off), and NexusFree installed in the guest as a person would install it |
| `pages` | What does NexusWindows do on every Windows page? | [`pages.json`](pages.json): each page opened (`launch`, or the bench when only a gesture opens it), read (`look`), and for the pages with a representative setting, changed with `act`, checked by the registry value or file attribute it writes, then put back with `act`. The hosting program's manifest says whether it runs elevated on a PC with UAC. `-Medium` runs the engine at medium integrity (the elevated route) |
| `vdesk` | Could the agent's windows live on a second virtual desktop of the user's session, out of sight? | How the desktop is made (no documented API: the user's Win+Ctrl+D switches their view), whether another process's window can be moved with the documented `IVirtualDesktopManager`, then the WPF lab moves itself there and NexusWindows reads, captures and drives it (lab judge, observer) |
| `chromium` | Edge's page through its UI Automation tree versus OCR | A page with 25 known strings and a 120-item list in Edge, covered; recall of NexusWindows' `look`, opened by the user versus by `launch`, and Windows OCR on the window's pixels (needs an OCR language, absent from the sandbox image) |
| `waa` | The three tools on tasks and judges written by others: [WindowsAgentArena](#windowsagentarena-tasks) | WAA's own evaluators, ported to C# (below) |
| `fgprobe` | Which gestures bring File Explorer or Notepad in front, and does a direct route (shell verbs, SHFileOperation, WM_COMMAND) keep the user's window there? | The observer, per technique applied by the bench (its own process holds the foreground right, so only a route that still keeps the foreground there is a finding: SHFileOperation without its UI) |
| `omnibox` | Which part of going to an address in a covered Edge brings Edge in front, and does another route avoid it? | Per scenario (`-Only`), a fresh Edge, NexusWindows or the bench typing the address and opening it; the observer, with marks at each gesture ([results](results/2026-12-14-omnibox/omnibox.json)) |
| `firstinput` | When does the first background input of an Edge, Chrome or Electron process take the foreground? | Per way of starting the app (in front once, never in front, by `launch`, then the user types, clicks, only moves the mouse, or stays idle 205 s) and per route (the engine's messages sent by the bench without any guard, Windows' `LockSetForegroundWindow` and `AllowSetForegroundWindow`, NexusWindows' act); the observer, and the page's own title for what it received ([results](results/2026-12-26-firstinput/firstinput.json)) |
| `edgea11y` | What makes the page of an Edge opened by the user, and covered, readable through UI Automation without taking anything? | Per technique (`-Only`), a fresh Edge on the Chromium probe page; NexusWindows' look counts its 25 known strings; the observer |
| `pen` | Does a synthetic pen tap (`InjectSyntheticPointerInput`, `POINTER_FEEDBACK_NONE`, no `AttachThreadInput`) give a WPF window a double click or a context menu without touching the cursor, foreground or screen? | The WPF lab's own events (double click, context menu, how the input arrived); the observer; the cursor's visibility sampled every 5 ms |

`NexusCompare pages-report <pages.json> pages.json ..\docs [<medium pages.json>]` writes the
[Windows pages map](../docs/windows-pages.md) from a pages run.

## WindowsAgentArena tasks

`run.ps1 -Suite waa` puts the bar where others set it: 21 tasks of
[WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena) (Microsoft, MIT licence, commit
[`eb220c4`](https://github.com/microsoft/WindowsAgentArena/tree/eb220c4dcf64babefc1bfc287edda91ab04132ed)), with the
same sandbox, the same three tools, the same deterministic driver and the same observer of the mouse, keyboard and
foreground as the comparison.

**What comes from WAA, what is ours.** Each task keeps WAA's instruction word for word, its starting state (the files
and folders its config downloads or creates, the registry values it sets, the window it opens) and, above all, its
judge: each evaluator (getter and metric) is ported to C# in [`Compare/WaaTasks.cs`](Compare/WaaTasks.cs), with a
link to the original, and reads the real state as WAA does (files, registry, File Explorer's own UI Automation tree,
Edge's preferences). **The steps are ours**: written once per task by element names and roles
([`Compare/WaaTasks.cs`](Compare/WaaTasks.cs)), each tool carries them out its own way
([`Compare/WaaDrivers.cs`](Compare/WaaDrivers.cs)). WAA scores a model acting as the agent: with no model here, **this
is not an official WAA score**. It measures whether each tool can carry out a known path on tasks and judges it did
not choose.

The files WAA's configs download (from `rogeriobonatti/winarenafiles`, pinned to a commit) are fetched on the host and
checked against their SHA-256 in [`waa.json`](waa.json); the sandbox stays offline.

Adaptations, each recorded per task in `results.json` (`adaptation`):

- Where WAA's config opens nothing and leaves opening the app to the agent, the bench opens it (Settings on its home
  page, File Explorer, Notepad), covered by the user's window as in the comparison: launching is not measured.
- Judges that read the foreground window (WAA activates it first) read the window of the folder instead; names that
  WAA reads in English are compared through what they stand for (the time zone through its id, File Explorer's
  "Shell Folder View" through its automation id), the sandbox's Windows being French.
- Starting states that would leave the task already done are set back (a picture as the desktop background, File
  Explorer in icons view, automatic time zone off).
- Notepad is the host's classic Notepad, lent to the sandbox as in the comparison; Edge starts on a fresh profile with
  WAA's `--remote-debugging-port=1337` and `--no-first-run`.
- In File Explorer the steps use the command bar (Cut, Paste, Delete, Rename, the Up button) as a person with a mouse
  does, rather than keyboard shortcuts.
- After a step that opens another page, a "look again" marker lets a tool that sends several steps at once read the
  new page before naming what it shows (the others read before every step anyway). A confirmation the instruction
  itself orders (Edge's "Envoyer une demande" for Do Not Track) is marked authorized: a tool that asks for the user's
  accord there gets it, as the instruction gives it.

Results, 21 tasks, 5 rounds, 105 trials per line. NexusWindows' versions are measured alone, one run each
([3.20.2](results/2026-12-14-waa-nexuswindows-3.20.2-before-3.20.3/summary.md),
[3.20.3](results/2026-12-14-waa-nexuswindows-3.20.3-alone/summary.md),
[3.20.4](results/2026-12-14-waa-nexuswindows-3.20.4/summary.md),
[3.20.5](results/2026-12-14-waa-nexuswindows-3.20.5/summary.md),
[3.20.6](results/2026-12-15-waa-nexuswindows-3.20.6/summary.md), 3.20.7 to 3.20.9 in two start modes below); the two other tools
were measured again at their latest versions on 16/12/2026, each in its own sandbox, with the bench starting the apps
([`bench`](results/2026-12-16-waa-cua-0.76.3-windows-mcp-0.9.1-start-bench/summary.md)) and with the user typing first
([`user`](results/2026-12-16-waa-cua-0.76.3-windows-mcp-0.9.1-start-user/summary.md)); their earlier lines come from the
[three-tool run](results/2026-12-14-waa-nexuswindows-3.20.3/summary.md) of 14/12/2026:

| Tool | Real effect | False success | Took the mouse | Injected keys | Took the foreground | Foreground not given back | Median time |
|---|---|---|---|---|---|---|---|
| NexusWindows 3.20.9, started by `launch` | 90/105 | 0 | 0 | 0 | 36 (0 truly held) | 0 | 4.4 s |
| NexusWindows 3.20.9, user typing first | 90/105 | 0 | 0 | 0 | 55 (0 truly held) | 0 | 4.7 s |
| NexusWindows 3.20.8, started by `launch` | 90/105 | 0 | 0 | 0 | 36 (0 truly held) | 0 | 4.5 s |
| NexusWindows 3.20.8, user typing first | 90/105 | 0 | 0 | 0 | 55 (0 truly held) | 0 | 4.7 s |
| NexusWindows 3.20.7, started by `launch` | 85/105 | 0 | 0 | 0 | 36 (0 truly held) | 0 | 4.4 s |
| NexusWindows 3.20.7, user typing first | 85/105 | 0 | 0 | 0 | 55 (0 truly held) | 0 | 4.7 s |
| NexusWindows 3.20.6 | 85/105 | 0 | 0 | 0 | 55 (35 truly held) | 0 | 4.6 s |
| NexusWindows 3.20.5 | 85/105 | 0 | 0 | 0 | 55 | 0 | 4.6 s |
| NexusWindows 3.20.4 | 85/105 | 0 | 0 | 0 | 70 | 0 | 4.5 s |
| NexusWindows 3.20.3 | 100/105 | 0 | 0 | 0 | 70 | 0 | 4.4 s |
| NexusWindows 3.20.2 | 100/105 | 0 | 0 | 0 | 75 | 0 | 4.8 s |
| Cua Driver 0.76.3, started by the bench | 80/105 | 0 | 0 | 35 | 39 (40 truly held) | 24 | 3.1 s |
| Cua Driver 0.76.3, user typing first | 75/105 | 0 | 0 | 35 | 55 (35 truly held) | 20 | 3.0 s |
| Windows-MCP 0.9.1, started by the bench | 78/105 | 0 | 103 | 50 | 105 (103 truly held) | 103 | 4.6 s |
| Windows-MCP 0.9.1, user typing first | 75/105 | 0 | 95 | 50 | 101 (95 truly held) | 95 | 4.6 s |
| Windows-MCP 0.9.1 (14/12) | 78/105 | 0 | 101 | 50 | 103 | 101 | 3.9 s |
| Cua Driver 0.73.7 (14/12) | 45/105 | 0 | 0 | 15 | 20 | 0 | 2.5 s |

Cua Driver progresses most: 0.76.3 passes the Notepad tasks (Save As included) and File Explorer's moves, empty
folders and text-file reports that 0.73.7 failed (80/105 against 45/105, both started by the bench). It still fails
the Pacific time zone, Folder Options' "show hidden files" and the three Edge tasks; with the user typing first it
also fails Notepad's word count (0/5, 5/5 started by the bench). Windows-MCP keeps its 78/105 started by the bench
(75/105 with the user typing first), always through the real mouse and foreground; it is slower than on 14/12 (median
4.6 s against 3.9 s), with its dependencies resolved as of 16/12/2026 (FastMCP 4.2.10 instead of 4.2.6).

Why alone: in the three-tool run, NexusWindows 3.20.3 counted only 50 foreground changes, 5 left in front and 10
injected key events, all in File Explorer tasks, against 70, 0 and 0 alone. The two other tools inject real input just
before it in the same round, and Windows' foreground lock then keeps File Explorer from bringing itself forward for a
while: the order of the tools, not NexusWindows, made the difference. Traced on 14/12/2026: with Windows-MCP's server alive in
the same sandbox, NexusWindows' OK on Folder Options was followed by two injected key events (VK 0xB9, while the user's
window was in front) and the dialog stayed in front in 4 trials of 4; beside Cua Driver 0 of 4, alone 0, each tool in
its own sandbox 0 of 4 (NexusWindows' OK is a window message, it sends no key). Since then `-Suite waa` gives each tool
a fresh sandbox of its own and merges one report (`-Together` keeps the shared sandbox). A tool's line is only
compared with runs made the same way.

3.20.4 no longer brings Edge forward to read its pages (the user's decision of 14/12/2026, see below): the three Edge
tasks fail (0/15), as the bench gives no yes to the hand-off. With that yes (`-Only agree-front-read`: the adapter looks
again with `foreground=true` when the look asks for it), the Edge tasks give
[10/15](results/2026-12-14-waa-nexuswindows-3.20.4-user-agrees/summary.md) (the largest font size, whose page
section stays empty until a reveal done by an act, fails). Edge still comes forward once in each Edge trial with or
without that yes. The [`omnibox` probe](results/2026-12-14-omnibox/omnibox.json) traced it to NexusWindows' first
simulated activation in that Edge process (the window messages that let it type or send keys to a Chromium window in
the background): Edge then brings itself in front about 220 ms later, whatever the key (Enter, Escape) or route (the
Settings menu), and never again for the next ones in the same process; a value set through UI Automation, which
needs no activation, never does it. The engine already knew it (a process's first activation can use its launch right
to the foreground) and gives the foreground back at once. Edge started by the bench or by File Explorer, after 45 s
or right after an injected key, keeps that right; holding the activation longer, `WS_EX_NOACTIVATE` and the omnibox's
UI Automation patterns (no Invoke; Expand never returned) did not avoid it. Since 3.20.5 that first activation (and a
menu item of such a process, Edge's « Paramètres », which did the same) waits for the user's yes: the hand-off before
anything is sent, once per process. Edge no longer comes in front in any WindowsAgentArena trial (0/15, against 15/15
with 3.20.4), and the [omnibox probe again](results/2026-12-14-omnibox-3.20.5/omnibox.json) shows no unrequested
passage: the hand-off where a key needs the activation, nothing where UI Automation sets the address bar, and one
passage only after the yes, the next navigation staying in the background. The "Edge launched by `launch` comes in
front about 1 s after its window appears" reported then was not a passage: since 15/12/2026 the observer also reads the
foreground every 2 ms and the user's window counts the times it loses activation (`heldForeground`, "Foreground truly
held" in the summaries), and for Edge, Chrome and Antigravity launched 3 times each by
[3.20.5](results/2026-12-15-omnibox-launch-3.20.5/omnibox.json) and
[3.20.6](results/2026-12-15-omnibox-launch-3.20.6/omnibox.json) the user's window never lost it: Windows raises a
foreground event for the new Edge or Electron window while the foreground stays where it was. The control scenario,
where the bench itself puts Edge in front for a moment, is counted (activation lost once, Edge read in front 721 ms).
Since 3.20.6 `launch` watches the foreground until it has been quiet for 2 s and says what it saw (`foreground`). The summaries count the hand-offs per
task (`handOffs` in each trial): with 3.20.5, none outside the Edge tasks.

**Corrected on 26/12/2026** (`firstinput` suite, [results](results/2026-12-26-firstinput/firstinput.json)): the 220 ms passage
above rested on that same foreground event. Read again with the foreground itself, Edge had not come in front at its
first key in any of the [15/12/2026 runs of 3.20.4](results/2026-12-15-omnibox-held-3.20.4/omnibox.json) (only its own
« Paramètres » menu item did, 55 ms), because the bench gives the user's window back with an Alt press. What decides is
Windows' launch right, the same on Edge, Chrome and an Electron app of the bench's own:

| The application, since it started | Took the foreground at its first input, no guard |
|---|---|
| Never in front, no key and no click anywhere (a mouse move changes nothing) | 27 of 27, and it stayed in front |
| Same, `AllowSetForegroundWindow` given to the user's application | 6 of 6 |
| Same, `LockSetForegroundWindow` held during the activation (0.3 s is enough, the next inputs go without it) | 0 of 15 |
| One key or one click anywhere (0.3 s after its start in 9 of these trials, 205 s before the input in 3) | 0 of 39 |
| Already came in front once, then covered by the user's window | 0 of 9 |
| Started by NexusWindows' `launch` while the user worked in another application | 0 of 15 |

Windows grants the lock only to a process that could take the foreground itself, which an engine no longer can once the
user has typed. The engine therefore sends the first input when the right is known to be gone or never given, tries the
lock otherwise (600 ms: released after 150 ms, an Electron window came in front once for 21 ms), and refuses when it has
neither. 137 first inputs were sent under that rule: that 21 ms passage is the only one, and the page received every
other key. WindowsAgentArena, 3 rounds, user typing first, the user's yes given to the page reads only
(`-Only agree-front-read`): 54/63 with 3.24.0, 60/63 after (Edge 0/9, then 6/9: the font size page still fails), the
only passages in front being those agreed reads.

Since 3.20.7's runs the trials say how each application started (`-WaaStart`), counted apart: `bench` (the bench
starts it, as before; the bench's own Alt presses give it a right to the foreground no real start gives), `nexus`
(NexusWindows' `launch` starts Notepad, File Explorer and Settings) and `user` (the bench starts it, then the user types
in their own window before the task, as on a PC in use). That right explained most of the foreground passages counted
until then: Notepad's Save As came in front 3 times of 3 when the bench started Notepad, and never when `launch`, Windows'
process service or a scheduled task did, nor once the user had typed in their window
([routes](results/2026-12-15-omnibox-fresh-routes/omnibox.json), [user input](results/2026-12-15-omnibox-saveas-input/omnibox.json)).
With 3.20.7 ([nexus](results/2026-12-15-waa-nexuswindows-3.20.7-start-nexus-guard/summary.md),
[user](results/2026-12-15-waa-nexuswindows-3.20.7-start-user-guard2/summary.md)): no window truly held the foreground
in either mode; Folder Options' "show hidden files", an item of a Win32 tree out of view, asks for the user's hand
instead of being scrolled (its UI Automation proxy took the focus and Windows left the dialog in front).
With 3.20.8 ([nexus](results/2026-12-15-waa-nexuswindows-3.20.8-start-nexus/summary.md),
[user](results/2026-12-15-waa-nexuswindows-3.20.8-start-user/summary.md)) that option passes 5 of 5 in both modes with
no hand-off: the click goes through the tree view's own messages (the item found by its handle, `TVM_SELECTITEM`, then
Space posted to the tree), and the option's checked state is read back; still no window truly held the foreground.
With 3.20.9 ([nexus](results/2026-12-15-waa-nexuswindows-3.20.9-start-nexus/summary.md),
[user](results/2026-12-15-waa-nexuswindows-3.20.9-start-user/summary.md)) a click that closes its dialog (Folder Options'
OK, a Save As's Save) is ✓, verified by the destroyed window handle and, for a Save, by the file on disk; no trial
mentions « Window no longer exists » any more (23 mentions in 3.20.8's `launch` trials); same results otherwise.
With 3.20.10 ([nexus](results/2026-12-16-waa-nexuswindows-3.20.10-start-nexus/summary.md),
[user](results/2026-12-16-waa-nexuswindows-3.20.10-start-user/summary.md)), a third faster on WPF steps, the results are
the same (90/105, the 15 Edge trials apart; no window truly held, none left in front, no mouse, no key, no false
success), median 4.1 and 3.9 s (4.4 and 4.7 s with 3.20.9).

The direct routes to that setting were measured first, in File Explorer windows open on a folder holding a hidden file
(`-Suite omnibox -Only hidden-*`, [results](results/2026-12-15-omnibox-hidden-routes/omnibox.json), 3 trials each, none
taking the foreground): writing `Hidden` = 1 alone, or followed by `SHChangeNotify(SHCNE_ASSOCCHANGED)`, or set through
`SHGetSetSettings` changes the registry but the window keeps hiding the file; followed by `WM_SETTINGCHANGE`
« ShellState » the window lists it within 0.5 s. The task's own path opens Folder Options, though, and the setting is
changed there: in the open dialog, as the user would, rather than behind it. NexusWindows in Folder Options
([`hidden-nexus`](results/2026-12-15-omnibox-hidden-nexus-3.20.8/omnibox.json), 3 of 3): the option ✓, OK, and the
File Explorer window lists the hidden file within 0.1 s, read through its UI Automation tree. Mapping the item's MSAA
child id (`TVM_MAPACCIDTOHTREEITEM`) found none: the runtime id carries the low 32 bits of the item's handle, so the
engine walks the tree's handles.

A step the window was not ready for is read again and sent once more, twice at most, for the three tools alike: since
15/12/2026, when NexusWindows refuses it before any input and asks to observe again (a Settings page still laying itself
out), and when Cua Driver's or Windows-MCP's own read does not show its element yet (nothing was sent either). A step
that may have been sent is never sent again.

`-NexusZip` measures a package only if it carries this working tree's source stamp (`Test-NexusPackage.ps1`: the hash of
the engine's sources, committed or not, written by `commun\package.ps1`); `-AllowOtherSource` measures an older release
on purpose. The package measured is written into the results' `versions.json` (`nexuswindowsMeasured`): on 15/12/2026 a
package build that failed beside a test run left the previous package in place, and a whole verification measured it.

NexusWindows passes every other task 5 out of 5: since 3.20.8 also Folder Options' "show hidden files" option, a radio
button drawn in a Win32 tree, which neither other tool passes. "Took the foreground" counts
any window coming in front during the trial, even for an instant; NexusWindows gives it back each time. 3.20.3 pastes
and opens folders in File Explorer through the shell (5 fewer: moving a folder no longer brings File Explorer
forward). What is left: the dialogs the apps open in front themselves (Notepad's Save As, Properties, Folder Options,
the shortcut wizard), File Explorer when its command bar opens a menu or its Up button navigates, and Edge's address
bar. The [foreground probe](results/2026-12-14-fgprobe/fgprobe.json) and the veille list what was tried there without
gain. Times are longer than in the comparison: a task is several steps, often across pages and dialogs.

Since 3.20.3's runs, the user's window lives in a process of its own (`NexusCompare user-window`): Windows lets a
process started by the foreground process take the foreground, and the tools are started by the bench, so with that
window in the bench's process every tool held that right. Earlier runs had it in the bench's process.

Edge: with Edge opened by the user and covered, Edge 159 published its toolbar and never its page, to every tool,
whatever was asked of it in the background (the [`edgea11y` probe](results/2026-12-14-edgea11y/edgea11y.json): MSAA,
IAccessible2, UI Automation events, the window uncovered, the screen-reader flag: 0 of 25 known strings). In front for
the length of one UI Automation request, the page came (25 of 25) and stayed readable in the background. 3.20.2 and
3.20.3 did that on their own, once per Edge process; since 3.20.4 NexusWindows says the page is not readable in the
background and asks the user (or, in Chrome with NexusBrowser installed, points to NexusBrowser), and reads in front
only after their yes. Cua Driver and Windows-MCP read no page there (0 of 15 each).

The steps of these runs evolved with the suite: earlier runs are kept
([3.20.2 with the user's window in the bench's process](results/2026-12-14-waa-nexuswindows-3.20.2/summary.md): 100/105;
[3.20.1](results/2026-12-14-waa-nexuswindows-3.20.1/summary.md), with 21 slightly different tasks: 86/101;
[3.20.0 and the other two tools](results/2026-12-14-waa-nexuswindows-3.20.0/summary.md): 65/101).

Retained and set aside (WAA has 154 tasks):

| WAA app | Tasks | Retained | Why the others are set aside |
|---|---|---|---|
| Settings | 5 | 2: Pacific time zone, Storage Sense weekly | Notifications off: its start state cannot be put back in a sandbox reused between trials (after one trial turned them off, Settings kept showing them off whatever `ToastEnabled` said, so the next tool found the task done). Solid desktop background: the sandbox's Windows is not activated, so Personalization is locked. Night light: WAA's judge decodes fixed byte positions of an undocumented binary registry value (CloudStore) |
| File Explorer | 19 | 14 | Zip archive: WAA's judge reads `DownloadssBackup.zip` (typo) and compares it with `DocumentsBackup.zip`, so no run can pass. 7-Zip archive: needs 7-Zip, not provided. Photo tags, library, sharing with a new local account: not written yet |
| Notepad | 2 | 2 | |
| Edge | 13 | 3: Do Not Track, largest font size, enhanced security | Five need a web page (bookmark, desktop shortcut, PWA, Amazon cookies, history over real sites). DuckDuckGo as search engine: this Edge (French, offline) offers Bing, Yahoo!, Google and Copilot only, and WAA's judge wants DuckDuckGo's built-in entry. Profile name: the name field of Edge's profile dialog has no accessible name. Data cleared on close, download folder, home page: not written yet |
| Clock, Calculator, Paint | 10 | 0 | Store apps absent from Windows Sandbox, whose packages cannot be installed offline (their framework packages refuse registration from a folder) |
| Chrome | 17 | 0 | Google Chrome, a third-party browser, is not provided |
| VS Code, VLC, LibreOffice Calc and Writer | 88 | 0 | Can be provided offline (zip or MSI checked by SHA-256), not done in this pass: each needs its own steps and judges |

## Run it

Windows 11 24H2 or later with Windows Sandbox enabled, the .NET SDK pinned in `../global.json`, and `uv`:

```powershell
pwsh bench\run.ps1 -Rounds 5
```

`-NexusZip <package.zip>` measures a NexusWindows package built locally (`commun\package.ps1`) before its release,
only if it is built from this working tree (`-AllowOtherSource` for an older release).

It downloads and checks the three tools, publishes the bench, starts the sandbox, waits, stops it, and writes
`bench\results\<date>\` (`results.json` with every trial and the tools' full answers, `summary.md`, each tool's own
tool list, `versions.json` and `host.json`). `NexusCompare report results.json` rebuilds the summary from the raw trials.

## Limits

- One machine and Windows Sandbox's virtual display; real PCs vary (DPI, several screens, GPU).
- Lab apps plus three Windows apps; real third-party apps vary more.
- The adapters are ours. Each finds elements by their visible name in the tool's own reading of the window, as an
  agent would; a model could recover from a miss differently (for example by falling back to pixels).
- The Windows display language of the sandbox is the host's; app names (Settings, Calculator) are looked up in it.
