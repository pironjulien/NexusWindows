# NexusWindows for Antigravity

<!-- mcp-name: io.github.pironjulien/nexus-windows -->

<img src="https://raw.githubusercontent.com/pironjulien/NexusWindows/main/plugin/antigravity/logo.png" alt="NexusWindows icon" width="96">

[![Release](https://img.shields.io/github/v/release/pironjulien/NexusWindows)](https://github.com/pironjulien/NexusWindows/releases)
[![Tests](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml/badge.svg)](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](https://github.com/pironjulien/NexusWindows/blob/main/LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](https://github.com/pironjulien/NexusWindows/tree/main/commun/engine)
[![MCP](https://img.shields.io/badge/MCP-server-7ee2a8)](https://modelcontextprotocol.io)
[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](#installation)

[![NexusWindows: Windows computer use for AI agents, in the background. Works with Claude, Codex and Antigravity.](https://raw.githubusercontent.com/pironjulien/NexusWindows/main/agy/docs/assets/banner.webp)](https://julienpiron.fr/nexuswindows/)

![NexusWindows for Antigravity: an AI agent fills and submits a form through act in a window that stays behind another one, five steps read back](https://raw.githubusercontent.com/pironjulien/NexusWindows/main/agy/docs/assets/demo.webp)

**Windows computer use for Antigravity, in the background.** An MCP server (`nexus-windows`, its plugin name in the NexusSystem catalog) that lets Google
Antigravity (Gemini) see and operate Windows desktop applications while the user keeps their mouse, keyboard and
foreground window. Built for a fast model: one look, then one batch of steps with label targets, and every reply
says what to do next.

Windows 10/11 (x64, ARM64) · native .NET 11, nothing else to install · MIT licence

Part of the Nexus family: [NexusWindows](https://julienpiron.fr/nexuswindows/)
([Claude](https://github.com/pironjulien/NexusWindows) ·
[Codex](https://github.com/pironjulien/NexusWindows) ·
[Antigravity](https://github.com/pironjulien/NexusWindows)),
[NexusBrowser](https://julienpiron.fr/nexusbrowser/) ([repo](https://github.com/pironjulien/NexusBrowser)),
[NexusAndroid](https://julienpiron.fr/nexusandroid/) ([repo](https://github.com/pironjulien/NexusAndroid)).
Project page: [julienpiron.fr/nexuswindows](https://julienpiron.fr/nexuswindows/).

## Why

Screenshot-and-click computer use moves the real cursor and brings windows to the front, so the person at the PC has
to stop working while the agent acts. Most Windows applications can be driven without that: native controls accept
window messages and modern frameworks expose UI Automation. This server acts in the background first, reads the
effect back, and only falls back to the real mouse or keyboard when the step allows it (`foreground=True`).

## NexusWindows family

One native engine exposes three MCP profiles, with tools shaped for each agent. They share the same background
techniques, safeguards and read-back. Use the [MCP cookbook](../commun/mcp-cookbook.md) for current requests, native
file dialogs, UTF-8 stdio and diagnosing blank Chromium content.

| | Claude | Codex | Antigravity |
|---|---|---|---|
| Install | `get.ps1` (one engine, three profiles) | `get.ps1` | `get.ps1` |
| Package | [GitHub release](https://github.com/pironjulien/NexusWindows/releases/latest) | [GitHub release](https://github.com/pironjulien/NexusWindows/releases/latest) | [GitHub release](https://github.com/pironjulien/NexusWindows/releases/latest) |
| Tools | `windows` `look` `act` `launch` `window` `notifications` `clipboard` `logs` | same | same |
| Folder | [`claude/`](../claude/README.md) | [`codex/`](../codex/README.md) | [`agy/`](../agy/README.md) |

Every step reports ✓ verified, = already done, ~ unknown (never replayed) or ✗ failed or refused. The three share the
guardrail policy, the foreground token, the emergency stop (Ctrl+Alt+Shift+Esc), a common journal format and a common
bench.

## Installation

Windows 10 or 11, x64 or ARM64. Nothing else to install: NexusWindows is one self-contained native program
(C#, .NET 11); no Python, Node.js or .NET runtime is needed.

**Let your AI install it**: NexusSystem detects your AI apps and sets up every profile.

```text
Install Nexus for me by following https://raw.githubusercontent.com/pironjulien/NexusSystem/main/INSTALL-AI.md
```

**By hand**, from the release files (no administrator rights; the NexusSystem app does the same for you):

```powershell
$r = 'https://github.com/pironjulien/NexusWindows/releases/latest/download'
Invoke-WebRequest "$r/get.ps1" -OutFile get.ps1
Invoke-WebRequest "$r/SHA256SUMS.txt" -OutFile SHA256SUMS.txt
(Get-FileHash get.ps1 -Algorithm SHA256).Hash    # must equal the get.ps1 line of SHA256SUMS.txt
gh attestation verify get.ps1 --repo pironjulien/NexusWindows --signer-repo pironjulien/NexusSystem   # optional: provenance
powershell -NoProfile -ExecutionPolicy Bypass -File .\get.ps1
```

It downloads `NexusWindows-win-x64.zip` or `NexusWindows-win-arm64.zip` from the latest release, checks it against the
release's `SHA256SUMS.txt`, installs the engine under `%USERPROFILE%\.nexus\nexus-windows`, and declares it to Claude
Code (or its nexus-windows plugin), Claude Desktop, Codex and Antigravity when they are on the PC. Run it again to
update; sessions already running keep their version. Remove it with `-File .\get.ps1 -Remove`.
Every release file has a build provenance attestation: `gh attestation verify <file> --repo pironjulien/NexusWindows --signer-repo pironjulien/NexusSystem`.

**Claude Desktop extension**: `nexus-windows-claude.mcpb` (ARM64 PCs: `nexus-windows-claude-arm64.mcpb`) from the
[latest release](https://github.com/pironjulien/NexusWindows/releases/latest) (Settings, Extensions, Install extension).

**By hand**: every client declares the same stable command,
`%USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe --mcp --agent <claude|codex|antigravity>`, for example in
JSON (`claude_desktop_config.json`, `mcp_config.json`):

```json
{ "mcpServers": { "nexus-windows": { "command": "C:\\Users\\you\\.nexus\\nexus-windows\\NexusWindows.exe", "args": ["--mcp", "--agent", "antigravity"] } } }
```

`NexusWindows.exe --register claude|codex|antigravity|all [--check] [--remove]` writes (or checks, or removes) these
declarations; an entry of your own is never changed.

## Tools

Eight listed MCP tools (the five below, plus `notifications`, `clipboard` and `logs`), named like the other NexusWindows tools (Claude, Codex); the older names (`computer_look`,
`computer_act`, `computer_click`...) stay callable as unlisted aliases.

| Tool | Purpose |
| --- | --- |
| `windows` | Application windows (`by_app=true`: grouped by application) |
| `look` | One line per element `[N] role « name » = « value » states @x,y`, without bringing the window forward; the image only when the tree is too thin, or on request (text first: 59 % fewer tokens, same score) |
| `act` | Several steps in one call (`kind`: click, typeText, setValue, check, uncheck, select, menu, key...; the same step schema as Claude and Codex), each read back: ✓ = ~ ✗ |
| `launch` | Open an application, document, folder, script or shortcut; the opening is read back. Steam adds CEF switches on a new start and reuses an existing instance; `restart` and local `devtools` are explicit options with identity and game/port checks |
| `window` | `restore`, `minimize`, `maximize`, `bottom`, `move`, `resize`, `front` (with `foreground=True`) or `close`: close a window (UI Automation, then `WM_CLOSE`) |

Tool descriptions, server instructions, tool and parameter names and tool replies are in English.

## What it does

- **Designed for Gemini**: golden rule *look, then act in one batch with label targets*; every action reply carries
  a one-line `next` (✓ done · = already done, do not redo · ~ effect not seen, look at the attached image · ✗ failure,
  cause and what to try) and, when the effect was not read back, a WebP image of the window (common Nexus image rule:
  ≤ 2000 px and 2.56 MP, lossless up to 3 MB, then 2 or 3 low bits dropped, then JPEG at the same size, never over 3 MB; not attached again when the screen is unchanged;
  `look(zoom=box_2d)` enlarges an area for small text). An
  unknown or failed result requires a fresh `look` before deciding the remaining actions. Anti-repeat guard (the
  three profiles): the same batch resent to the same window, with no `look` of it in between and the window
  unchanged since that batch, is refused and nothing is sent; a changed window (next page, new value) lets it
  through. `repeat=true` repeats on purpose a batch that was verified (✓); it never authorizes replaying an uncertain
  (~) or failed (✗) input, which needs a `look` first.
- **Background first, even with `foreground=True`**: a `box_2d` or (x, y) target is mapped to the element under the
  point in the window's own UI Automation tree (covered windows included) and handled like a label target; a click on
  a text field *retains* it, so `type` without target, `ctrl+a`, `ctrl+v` and erase keys become background writes
  read back (after a Tab, `type` without target goes to the field that then holds the focus); plain keys are posted (`WM_KEYDOWN`/`WM_KEYUP`) in Win32, WinForms and WPF. Real mouse and keyboard only
  as a fallback with `foreground=True`; otherwise an explicit refusal (`needs_foreground`) and nothing is sent. One
  exception: a key the application ignores when posted (WPF Ctrl+K) goes by the real keyboard in a brief foreground
  lease once the user pauses, their window given back at once (1.2 to 1.4 s in front on the 9 November 2026 bench, 3.17.11);
  `fallback:false` on the step refuses it instead.
- **Per UI family**: Win32 → direct messages (`BN_CLICKED`, `BM_SETCHECK`, `EM_REPLACESEL`, `CB_SETCURSEL` /
  `LB_SETCURSEL` with their notifications, menu `WM_COMMAND`; an option of a tree view in a dialog box, such as Folder
  Options' "show hidden files", by `TVM_SELECTITEM` then Space posted to the tree, its checked state read back); WinForms → UI Automation then messages; WPF, UWP,
  Chromium → UI Automation only. Never UI Automation Invoke on a Win32 button (its proxy activates the window) nor
  Select on a Win32 list (silent). A lists choice is read back as its selected item; a virtualized WPF list realizes
  an option out of view before selecting it; a wheel on a Win32 or WinForms list is read back through its scroll bar.
- **One cross-process read**: the window-scoped UI Automation tree is read in one round trip
  (`IUIAutomationCacheRequest` + `BuildCache`, `AutoSetFocus = False`). A truncated or failed read is reported
  (`uia.status`, `warning`), never a silent empty list.
- **Read-back after every action**: `verified` true/false/None from a real read (field value, check state,
  selection, focused element, window title, image); `success` is never true on "command sent" alone. Steps accept a
  postcondition `expect` (an exact state already true: step skipped, status `already-satisfied`; a mere presence, absence
  or text already true: refused, nothing sent; false after: step failed).
  A batch stops at the first failed or refused step, before sending the next action, with no automatic replay; a step
  sent without a postcondition stops it too unless the next step names its own target or is a key after a delivered key.
  A verified postcondition establishes the effect and allows the batch to continue; an unknown effect requires
  observation before preparing the remaining steps.
- **The user's physical input via Raw Input** (injected input ignored): wait for a pause before any real mouse or
  keyboard action, and stop at the next checkpoint if the user touches keyboard or mouse (`interrupted`).
- **Guards in the code, not only in the instructions**: the window is always named (never the foreground one by
  default, ambiguous titles refused with the candidates); an ambiguous label is refused with the candidates; the
  target window is read back in the foreground right before every `SendInput`; password managers (KeePass,
  KeePassXC, Bitwarden, 1Password, Dashlane, NordPass, RoboForm, LastPass) are never looked at, captured or driven;
  the sign-in screen, lock screen and UAC prompt are refused. An action labelled pay, buy, order, transfer money,
  send, publish, delete permanently, uninstall, format, reset, cancel a subscription, erase data or make a repository
  public, Shift+Delete outside a text field and any button but a refusal in a dialog that deletes for good need `confirm: true` on the step, and so does any key, `submit` or coordinate click that would trigger one.
  Where no published name or text tells what a click or a drag presses (self-drawn window, canvas, unnamed button), the
  text read there by OCR is judged; without text the gesture goes and its step says so. Not judged: a key (Enter, Space)
  on a button that the window draws without publishing it, and the place where a drag drops.
  The current explicit end-to-end request or approval covers preparation and confirmation dialogs for the same
  operation: compare fresh action summaries and use fresh exact single-use tokens without another user question
  when covered. Otherwise ask at most once for the missing decision; a material scope change is separate. This
  preserves token matching/expiry and does not whitelist update buttons. Existing public extension updates retain
  their authorized package, visibility and review/automatic-publication mode; see the [approval cookbook](../commun/mcp-cookbook.md#one-user-approval-for-one-complete-operation).
- **Clipboard**: never used on its own; only the `clipboard` tool writes to it, as a loan: the user's content is set
  aside format by format and given back once an `act`'s Ctrl+V is read back in its field, on `restore`, or after 61.8 s
  at the latest (never if they copied something meanwhile).
- **Agent at work**: while an action runs (`act`, opening, closing, focusing and the action aliases; never
  the reads), a small logo spins on itself in the bottom-right corner of the driven window's screen, like a game
  loading screen (the logo and its shadow only, no halo), and goes away 1.6 s after the last action. Always on top, borderless,
  click-through, never activated, absent from the taskbar and excluded from screen captures.
  `NEXUS_WINDOWS_INDICATOR=0` turns it off.
- **Shared with the other desktop agents of the PC**: foreground token (`%USERPROFILE%\.nexus\foreground.lock`) and
  emergency stop (Ctrl+Alt+Shift+Esc, `%USERPROFILE%\.nexus\stop`), the same file protocols as
  [NexusWindows for Claude](https://github.com/pironjulien/NexusWindows/tree/main/claude#working-alongside-other-agents).

### Elevated windows

Windows keeps a program that is not elevated from driving a window that runs as administrator (regedit, an
administrator console, an elevated Task Manager): User Interface Privilege Isolation refuses its messages, input and
UI Automation patterns. When [NexusFree](https://github.com/pironjulien/NexusFree) is installed, the engine starts an
elevated helper of its own the first time such a window is driven (about 2 s), and sends that window's requests to it;
every other window stays with the engine. The helper runs with the account's own elevated token in the user's session,
as a child of the engine; both check each other (process ids, executable, account) before the first request; it ends
with the engine or after 10 minutes without a request. Nothing is installed or loosened in Windows (no UIAccess
signing, no service, no policy). Without NexusFree the step is refused before anything is sent, with the reason; a
window of a SYSTEM process is never driven.

### Hand-off, last resort

A step with no background route is refused before any input, and the answer carries `handOff.ask`: one fixed
sentence, in the Windows display language, for the AI to relay word for word ("I can't do this without the mouse: can
you leave me the PC for 10 seconds? ..."; in French « Je n'y arrive pas sans la souris : tu me laisses le PC 10
secondes ? ... »). Only after the user's yes does the AI repeat the step with `foreground=true`; the engine then waits
for the user's hands to be off, acts under the shared foreground token and gives the foreground back.

A browser page that is not readable in the background (Edge 159 and Chrome build a page's accessibility only for a
reader while the browser is in front) is never read by bringing the browser forward on the engine's own initiative.
`look` says so: in Chrome with [NexusBrowser](https://github.com/pironjulien/NexusBrowser) installed (its native
messaging host `com.nexus.browser_auth` declared to Chrome and its manifest on disk), that the page is read through
NexusBrowser's tools; otherwise it returns `handOff.ask` ("I can't read this page without bringing the browser in
front: ..."; NexusBrowser is offered for Chrome only, the browser it drives). Only after the user's yes does the AI
look again with `foreground=true`: the engine waits for their hands to be off, brings the browser in front for one
read (600 ms at most) and gives their window back; the page then stays readable in the background.

In a Chromium or Electron app (Edge, Chrome, Electron apps), typing and keys go through a simulated activation (window
messages; the user's window stays in front). Windows gives some applications the right to come in front once when they
start, and a process that still has it would use it at its first activation. Windows takes that right back as soon as
the user presses a key or clicks, anywhere: from then on, and in an application NexusWindows' own `launch` started while
the user worked elsewhere, the first input goes like the next ones, without asking. Otherwise it goes
under Windows' own foreground lock (no application can put itself in front while it is held) when Windows grants it to
NexusWindows, and is refused before anything is sent when it does not: the answer then says which background route works
now (`instead`: set the value, click the button, menu item or highlighted palette entry instead of Enter; none for a
choice in a drop-down list), that the same step will go once the user has pressed a key or clicked (`later`), and gives
the same `handOff.ask` as a last resort. What UI
Automation does directly (a field's value, invoke, toggle, selection, expand, a menu the page draws) needs no activation
and never asks. An item of a browser's own menu (Edge's Settings) does bring the browser in front, so it waits for the
user's yes: open the page by its address, as soon as a key can go.

## Measurements

The current figures are in [`bench/README.md`](https://github.com/pironjulien/NexusWindows/blob/main/bench/README.md).

Earlier, [the 9 November 2026 benchmark](https://github.com/pironjulien/NexusWindows/blob/main/docs/benchmarks/2026-11-09-cua-driver/README.md) compared
the common engine (3.17.10, each of the three profiles) and Cua Driver 0.44.0 on the same covered lab windows (Win32,
WinForms, WPF, Electron, Edge), the application as the judge, 116 trials each.

| 116 trials, target covered | NexusWindows 3.17.10 (each profile) | Cua Driver 0.44.0 |
|---|---|---|
| Real effect | **102** | 50 |
| False success (reported done, the app got nothing) | **0** | 16 |
| Refused before sending anything (needs the foreground) | 14 | 0 |
| Trials with an intrusion (foreground, cursor or clipboard) | 4 (WPF Ctrl+K: brief foreground lease, 1.2 to 1.4 s since 3.17.11, 3.4 to 3.9 s before; launch: activation event only, 0 ms) | 11 |

Raw results and every task are in that folder. Benchmarks of the earlier Python engine (October 2026) were retired
with it.

## Architecture

The Antigravity profile is served by the common C# (.NET 11) engine (`commun/engine/`, started as
`NexusWindows.exe --mcp --agent antigravity` through the stable launcher `commun/launcher/`), with the shared safety
policy `commun/garde-fous.json`. `plugin/antigravity/` (at the repository root) holds the Antigravity plugin and its agent guide
(`SKILL.md`), installed by `NexusWindows.exe --register antigravity`.

## Privacy

NexusWindows for Antigravity runs entirely on your PC. It has no account, no telemetry, no analytics and no network request
of its own (updates come from running get.ps1 or NexusSystem again). DevTools connections stay on `127.0.0.1`.

- **What it reads**: window titles, the UI Automation tree and window images of the applications the agent works in,
  only when a tool is called. Password managers and the secure desktop are never inspected nor driven. The OCR
  fallback uses the Windows built-in engine on the PC; no image leaves it. The `notifications` tool reads the Windows
  notification database read-only, masking security codes.
- **Where it goes**: tool results are returned to Antigravity, which may send them to Google under its own privacy policy;
  NexusWindows sends nothing anywhere else.
- **What it stores**, under `%USERPROFILE%\.nexus\`: the engine and its stable launcher (`nexus-windows\`), per-agent
  state (debug log without typed text, routines you chose to remember, throwaway browser profiles deleted
  afterwards), the shared foreground token and emergency-stop state, and a short monthly journal
  (`journal\windows\<agent>\`: app executable name, action, technique, outcome, duration; never typed text, screen
  text, labels, titles or paths).
- **Removing it**: run get.ps1 with `-Remove` (declarations removed, engine files deleted), then delete
  `%USERPROFILE%\.nexus\nexus-windows` (saved routines, logs, backups of your AI apps' files) and
  `%USERPROFILE%\.nexus\journal\windows` (journal) if you want these gone too.

Questions or concerns: open an issue on this repository.

## Limits

- Windows only. Tool descriptions, tool replies and code comments are in English.
- In the background, keyboard input is refused in UWP/WinUI and Firefox, and Ctrl/Alt shortcuts in WPF; Tk gets keys
  and shortcuts through a simulated focus (`WM_SETFOCUS` to that window only), clicks sent with the mouse button marked
  pressed for its thread, and lists scrolled through their native scroll bar;
  Chromium/Electron receives keys, shortcuts and typing through a simulated activation, checked by read-back (`~` if
  nothing changes). For web pages, [NexusBrowser](https://github.com/pironjulien/NexusBrowser) is more reliable.
- A drag stays in the background on a page with a DevTools port and on Paint's drawing canvas, read back there (not on
  Paint's recent versions, whose WinUI canvas ignores posted input). Elsewhere it follows the real mouse and is refused; a
  slider takes `setValue` with its number instead.
- An effect with nothing readable stays `~` (not verified).
- Still refused in the background, with the cause read in each toolkit's source: WPF clicks at a point, wheel and
  shortcuts (WPF drops a click while the real cursor is not over its window); a wheel on a covered Chromium canvas
  (Chromium routes it to the window on top), or on a PARTLY visible Tk window (an entirely covered one is moved off
  screen for the wheel, then put back, since 3.4.0); a click at a point of a covered Electron page that has gone
  `hidden`.
- Menus an application draws itself: LibreOffice's (VCL) are walked in the background since 3.20.18, each item found
  by its words read by OCR (one misread letter is tolerated when no other item is close) and clicked by posted messages
  (`menu` « Sheet > Insert Sheet at End... »); the items of a submenu (« Data > Calculate > Recalculate ») are reached by
  posted arrows, each run only once it is seen highlighted (3.23.0); a greyed item leaves its menu open, which is closed again and reported `~`. Qt's (VLC) open in a
  window listed as « (popup) », whose items are clicked by index (3.20.14); a Qt drop-down cannot be picked by name
  (click it, then the option in its popup). The menu bar a Chromium or Electron page
  draws (VS Code) is walked in the background at any depth (`menu` « File > Preferences > Settings »), or opened by a
  click on `menuitem:File` (3.23.0).
- Every Windows page (Settings, Control Panel, MMC consoles, system tools, Explorer and properties dialogs, common
  dialogs) is mapped in [docs/windows-pages.md](../docs/windows-pages.md): what works in the background, what needs
  elevation, and the equivalent command when the agent has a shell.

## Development

From the repository root (the folder of `global.json`):

```powershell
./test.ps1    # dotnet test (engine, launcher, installers), offline
```

Build and test outputs go to `%USERPROFILE%\.nexus\build\nexuswindows`, never into the source tree.

## Licence

MIT, see [LICENSE](https://github.com/pironjulien/NexusWindows/blob/main/LICENSE). Copyright (c) 2026 Julien Piron.
