# NexusCompare: NexusWindows, Cua Driver and Windows-MCP on the same tasks

A reproducible bench that drives three Windows desktop-control MCP servers through the same tasks, in a disposable
Windows Sandbox, and measures what each one really does to the apps and to the person's mouse, keyboard and
foreground.

| Tool | Version | Started as |
|---|---|---|
| [NexusWindows](https://github.com/pironjulien/NexusWindows) | 3.20.0 (`NexusWindows-win-x64.zip`, built locally from the release commit; its SHA-256 is in `local-nexuswindows.json`) | `engine\NexusWindows.exe --mcp --agent claude` |
| [Cua Driver](https://github.com/trycua/cua) (cua-driver-rs) | 0.73.7 (`cua-driver-rs-0.73.7-windows-x86_64-binary.zip`) | `cua-driver.exe mcp` |
| [Windows-MCP](https://github.com/CursorTouch/Windows-MCP) | 0.9.1 (PyPI, Python 3.14.8, dependencies locked in `windows-mcp.lock`) | `python -I -m windows_mcp serve` |

Exact URLs and SHA-256 of every download are in [`versions.json`](versions.json); `run.ps1` refuses a file that does
not match. (Windows-MCP's MCP handshake reports the version of FastMCP, 4.2.6, not of the package.)

Latest run: [`results/2026-12-14-nexuswindows-3.20.0/summary.md`](results/2026-12-14-nexuswindows-3.20.0/summary.md)
(raw trials in `results.json`). Earlier runs are kept: [3.19.1](results/2026-12-14-nexuswindows-3.19.1/summary.md),
[3.19.0](results/2026-12-14-nexuswindows-3.19.0/summary.md), [3.18.16](results/2026-12-13-nexuswindows-3.18.16/summary.md),
and the first one, [3.18.13](results/2026-12-13-nexuswindows-3.18.13/summary.md), whose Notepad failure and
unconfirmed menus led to 3.18.16. Other suites (below): [elevated windows](results/2026-12-14-elevated/) (before with
3.18.16, after with 3.19.0), [Windows pages](results/2026-12-14-pages/), the [pen probe](results/2026-12-14-pen/pen.json),
the [virtual desktop probe](results/2026-12-14-vdesk/vdesk.json) and [Chromium UIA versus OCR](results/2026-12-14-chromium/chromium.json).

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
| `pen` | Does a synthetic pen tap (`InjectSyntheticPointerInput`, `POINTER_FEEDBACK_NONE`, no `AttachThreadInput`) give a WPF window a double click or a context menu without touching the cursor, foreground or screen? | The WPF lab's own events (double click, context menu, how the input arrived); the observer; the cursor's visibility sampled every 5 ms |

`NexusCompare pages-report <pages.json> pages.json ..\docs [<medium pages.json>]` writes the
[Windows pages map](../docs/windows-pages.md) from a pages run.

## Run it

Windows 11 24H2 or later with Windows Sandbox enabled, the .NET SDK pinned in `../global.json`, and `uv`:

```powershell
pwsh bench\run.ps1 -Rounds 5
```

`-NexusZip <package.zip>` measures a NexusWindows package built locally (`commun\package.ps1`) before its release.

It downloads and checks the three tools, publishes the bench, starts the sandbox, waits, stops it, and writes
`bench\results\<date>\` (`results.json` with every trial and the tools' full answers, `summary.md`, each tool's own
tool list, `versions.json` and `host.json`). `NexusCompare report results.json` rebuilds the summary from the raw trials.

## Limits

- One machine and Windows Sandbox's virtual display; real PCs vary (DPI, several screens, GPU).
- Lab apps plus three Windows apps; real third-party apps vary more.
- The adapters are ours. Each finds elements by their visible name in the tool's own reading of the window, as an
  agent would; a model could recover from a miss differently (for example by falling back to pixels).
- The Windows display language of the sandbox is the host's; app names (Settings, Calculator) are looked up in it.
