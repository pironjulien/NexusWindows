# NexusWindows for Claude

<!-- mcp-name: io.github.pironjulien/nexus-windows -->

<img src="https://raw.githubusercontent.com/pironjulien/NexusWindows/main/claude/mcpb/icon.png" alt="NexusWindows icon" width="96">

[![Release](https://img.shields.io/github/v/release/pironjulien/NexusWindows)](https://github.com/pironjulien/NexusWindows/releases)
[![Tests](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml/badge.svg)](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](https://github.com/pironjulien/NexusWindows/blob/main/LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](https://github.com/pironjulien/NexusWindows/tree/main/commun/engine)
[![MCP](https://img.shields.io/badge/MCP-server-7ee2a8)](https://modelcontextprotocol.io)
[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](#installation)

[![NexusWindows: Windows computer use for AI agents, in the background. Works with Claude, Codex and Antigravity.](https://raw.githubusercontent.com/pironjulien/NexusWindows/main/claude/docs/assets/banner.webp)](https://julienpiron.fr/nexuswindows/)

![NexusWindows: an AI agent fills and submits a form in a window that stays behind another one, then reports five verified steps](https://raw.githubusercontent.com/pironjulien/NexusWindows/main/claude/docs/assets/demo.webp)

**Windows computer use for Claude, in the background.** An MCP server (`nexus-windows`, its plugin name in the NexusSystem catalog) that lets Claude Desktop
and Claude Code see and operate Windows desktop applications while the user keeps their mouse, keyboard and
foreground window.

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
window messages, modern frameworks expose UI Automation, and Chromium can be reached through its accessibility tree.
NexusWindows is built on three ideas:

- **Like a person, only better.** Claude reads each control (role, name, value, state) instead of guessing from
  pixels, sends a batch of steps in one call, and every step is read back in the application itself: ✓ verified,
  = already done, ~ unknown (never replayed), ✗ failed or refused. No false success in
  [the benchmark](#measurements).
- **Native to Windows.** One self-contained C# .NET 11 program, nothing else to install. Per UI family (Win32,
  WinForms, WPF, UWP/WinUI, Chromium/Electron) it uses a technique that was **measured** not to steal focus.
- **Invisible.** You keep your mouse, keyboard and foreground window while Claude works; the real mouse or keyboard is
  only used when you explicitly allow it.

Anthropic's own computer use is a beta in Claude Desktop for Pro, Max and Ultra, and for Team and Enterprise once an
owner turns it on
([Claude Help Center](https://support.claude.com/en/articles/14128542-let-claude-use-your-computer-in-cowork)).
NexusWindows for Claude is a local MCP server: it works the same in Claude Desktop and Claude Code, on any plan that
allows local MCP servers, and alongside Anthropic's own when both are on.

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
{ "mcpServers": { "nexus-windows": { "command": "C:\\Users\\you\\.nexus\\nexus-windows\\NexusWindows.exe", "args": ["--mcp", "--agent", "claude"] } } }
```

`NexusWindows.exe --register claude|codex|antigravity|all [--check] [--remove]` writes (or checks, or removes) these
declarations; an entry of your own is never changed.

## Tools

| Tool | Purpose |
|---|---|
| `windows(filter)` | Application windows, front to back: hwnd, title, process, UI family, size; `[hidden]` Store apps launched in the background (never shown, still drivable); then the taskbar and the desktop |
| `look(window, show, query, within, region, detail, marks)` | Numbered `[N]` elements (role, name, value, state, position), without bringing the window forward; dense windows list a skeleton without layout wrappers and name their regions for `within=N`; text first: the image only when the tree is too thin or after an unverified step (`show="both"` always attaches it); also `window="taskbar"`, `"desktop"`, and `"screen"` (the whole screen with each window's place) |
| `act(steps, window, then, foreground, remember, routine, params)` | Several steps in one call, each read back, then the updated state; Windows panels `"quick settings"`, `"notifications"`, `"start"` with `foreground=true` |
| `launch(app, args, devtools, restart)` | Start an application (Start menu name, Store app, executable), a folder, a document or an address (`ms-settings:<page>`, `mailto:`, `https:`) without giving it focus; the opening is verified |
| `window(action, ...)` | Restore behind, minimize, maximize, close, move, resize |
| `notifications(limit, app)` | Windows notifications read from their database (read-only), nothing opened on screen; security codes masked |
| `clipboard(action, text)` | `read` (default): copied text (security codes masked), copied file paths, whether an image is there; `write`: lends the clipboard to the task, the user's content given back once an `act`'s Ctrl+V is read back in its field, with `restore`, or after 61.8 s at the latest (never if they copied something meanwhile); content a password manager marked private is never read |
| `logs(count, errors_only, source, tool, since)` | Debug log: each call's app, engine version, session, cause of a failure, techniques tried and durations, merged with the shared journal's gestures; server state |

A step is `kind` + its fields + an optional `expect` (the same step schema for Claude, Codex and Antigravity). Kinds:
`click`, `double_click`, `right_click`, `setValue` (`value`), `clear`, `typeText` (`text`), `key` (`key`), `select`
(`option`), `check`, `uncheck`, `expand`, `collapse`, `secondary` (`action`), `menu` (`path`), `scroll` (`scrollY`,
`scrollX`), `drag` (`from`, `to`), `hover`, `focus`, `wait`; an unknown kind is refused with this list. The element is
`target`: an `[N]` from the last `look`, a visible name (`"OK"`), a role-qualified name (`"button:OK"`,
`"edit:Name"`, `"checkbox:Subscribe"`) or an `x,y` point in the last image; or `selector` (`automationId`, `role`,
`name`). The older form (`do` for `kind`, `check` for `expect`) is still accepted, never mixed with this one.

`look`, `act` and `launch` answer in text, once: a report line (`act`, `launch`), then one line per element (`[N]`, role,
name, value, states, automation id); `look(format="json")` gives the same data as JSON. `windows`, `window`,
`notifications` and `logs` also return structured content (MCP `outputSchema` and `structuredContent`:
window rows, notifications, log records) beside the same text, for clients that read data rather than prose.

## Usage

Typical flow: `look(window="Notepad")`, then one `act` with all the steps, then read the per-step report.

```text
act(window="Settings form", steps=[
  {"kind": "setValue", "target": "edit:Name", "value": "Ada"},
  {"kind": "check",    "target": "Subscribe"},
  {"kind": "click",    "target": "button:Save", "expect": {"text": "Saved"}}
], remember="save-form")
```

Later: `act(window="Settings form", routine="save-form")`.

## What it does

### Only what changed (`act` by default, `show="changes"`)

After an action on a window already listed, `act` returns only what changed since that list (`look(show="changes")` does
the same): `+` added, `~` changed (text, state or moved) with what it was, `-` removed; every other element keeps its
`[N]`:

```text
~ [59] text "L’affichage est 56" focused=true id=CalculatorResults (was "L’affichage est 8")
```

An element its application renames is followed by its automation id, else by its place. The answer also names the windows
that opened or closed since the steps began (`windowsOpened`, `windowsClosed`): a dialog is aimed at without listing the
windows again. A step whose effect was not proved stays `~`: the changes are what the AI judges it by; when nothing
changed, the answer says so and joins the image. `then="elements"` returns the whole list. A common scroll of many elements is one line naming them as ranges (`[2-21]`), not a full list. Comparison is
made in the window's own frame, so moving the window is not a change. A removed `[N]` is never given again, and an
element whose change was cut from a long report loses its `[N]` until the next `look`. When almost everything changed
(60 %), the full list is returned. Measured on the 1,113 acts of two WindowsAgentArena runs that can be compared: 2.7
times shorter than the full list.

### Text read from the image (OCR fallback)

When a window publishes almost no UI Automation elements (fewer than 6: Tk, canvases) or a Chromium page stops
publishing its content, the text of the window image is read with the Windows built-in OCR engine
(`Windows.Media.Ocr`, local, offline) and listed as `[N] Text "…" (OCR)` with its position; such an element can be
targeted by number or by name (click at its position, recomputed if the window moved). The safeguards also read the image
before a click or a drag where no published name tells what is there (see [Security](#security)). Measured on the lab apps: 10 to
21 ms per window; text correct 16/16 (WPF), 20/23 (Edge), 6/7 (Tk).

### Four outcomes per step

Each step is reported as one of:

- `✓` the effect was read back (value, state, window, image). A click with no `expect` is also proven by the
  clicked element's own state read back (checked, expanded, selected), or by its dialog closing (handle destroyed);
- `=` the state requested by the step's `expect` was already true, so nothing was sent;
- `~` the input was sent but its effect was not read back (never counted as a success). A click or menu choice the
  application acknowledged stays `~` and says so: the UI Automation "Invoked" event (WPF, Chromium, Electron), or,
  for a Win32 button or menu command, the application's window returning from the `WM_COMMAND` it was sent (like a
  real button sends it). Acknowledged means the click arrived, not what it produced: `expect` checks that. A click
  the control acknowledged is never sent again by another technique;
- `✗` failure, refusal, or postcondition not met; the batch stops there.

A batch ends with a tally of the four counts.

### Postconditions (`expect`)

A step may carry `expect`: one element (`element`: `[N]` or a name, or `selector`) and the state it must reach
(`field`: `value`, `name`, `checked`, `selected`, `expanded`, `focused`, `disabled` or `description`, with `equals`, or
`includes` for part of a text), `exists: false` for an element gone, `text` for a text the window shows (`gone: true`:
no longer shows), `title` for the window title, `all` for several. `setValue`, `typeText`, `select`, `check` and
`uncheck` infer their own. An exact state (`equals`, `title`) already true before the step: the step is skipped (`=`). An
`exists`, `text` or `includes` already true proves nothing of the gesture: refused before any input. True after: `✓`.
False after: `✗` and the batch stops. A state the element does not publish stays unknown, never false.

### Routines

`act(remember="name")` saves a batch only if every step ended `✓` or `=` and every target is a visible name (never an
`[N]` or a point). `{{x}}` marks variable text, filled at replay with `params`. `act(routine="name")` finds each
target again by name and re-verifies every step; an application update is reported and a failed replay marks the
routine for review. Routines are stored per executable under `%USERPROFILE%\.nexus\nexus-windows\state\claude\routines`. An
optional mirror folder (`NEXUS_ROUTINES_MIRROR`) can share definitions between PCs; typed text is never mirrored in
clear (a routine whose text is not a `{{x}}` template stays local).

### Verified opening of paths

`launch(app=<folder or document>)` opens through the file association (ShellExecuteEx, no activation requested), then
checks what actually opened: the folder shown in File Explorer (read through Shell.Application) or a window titled
with the file name.

### Per UI family

- **Native Win32**: direct messages to controls (`BN_CLICKED`, `CB_SETCURSEL`/`LB_SETCURSEL` with their notification,
  `EM_REPLACESEL`, menu `WM_COMMAND`, `TCM_SETCURFOCUS`; an option of a tree view in a dialog box, such as Folder
  Options' "show hidden files", by `TVM_SELECTITEM` then Space posted to the tree), read back. UI Automation is avoided where it was measured to
  steal focus (button Invoke) or to fail silently (list Select). A lists choice is read back as its selected item, and
  a wheel posted to a list (or any control with a scroll bar) is read back through that scroll bars position.
- **Win32 and WinForms drop-down lists**: opened and closed with `CB_SHOWDROPDOWN`, read back with
  `CB_GETDROPPEDSTATE` (`expand`, `collapse`, or `click` on the list). Choosing in an open list closes it first
  (Windows treats that close as a cancel and would drop a choice made before it), then sends `CB_SETCURSEL`,
  `CBN_SELCHANGE` and `CBN_SELENDOK` to the parent and reads the application back (index and label); an empty or other
  value is `✗`. While a list is open its UI Automation tree is not walked (it chains to every top-level window of the
  desktop): the options are read from the ComboLBox pop-up itself.
- **WinForms, WPF, UWP, WinUI**: UI Automation with `AutoSetFocus` disabled and bounded timeouts. A WPF drop-down list
  left open by a choice is closed and the choice read back. An option of a virtualized list (WPF ListBox) scrolled out
  of view is found by its exact name (UI Automation ItemContainer) and realized before it is selected.
- **Chromium and Electron, without activation**: for an app already open without DevTools, multiline fields, rich
  editors, `<select>`, keys and Ctrl/Alt shortcuts go through a *simulated activation*: `WM_NCACTIVATE` and
  `WM_ACTIVATE` are sent to that window only (Chromium takes its activation state from these messages; Windows does
  not change the foreground), DOM focus is set with MSAA `accSelect(SELFLAG_TAKEFOCUS)` and read back, characters go
  as `WM_CHAR`, and the deactivation is *posted* so it is processed after them. The page receives trusted `keydown`
  and `input` events. One caveat was measured: when no key was pressed and nothing clicked since an app started, it may
  still hold the right to come in front that Windows gave it at its launch. Its first simulated activation then goes
  under Windows' foreground lock, or is refused when Windows does not grant that lock (see below). Apps started with `launch(devtools=true)` are driven through the DevTools protocol instead. A web page
  embedded in another application (WebView2, such as the Feedback Hub) has no Chromium window of its own to activate:
  its text fields are written through UI Automation Value (`setValue`, and `typeText` appended to the current value),
  read back.
- **Steam (CEF in an SDL frame)**: recognised as Chromium; `launch(app="Steam")` adds Steam's own
  `-cef-disable-occlusion -cef-force-accessibility` switches so the UI stays readable while covered.
- **Tk**: no UI Automation; its text is found by the OCR fallback. Clicks are sent with the mouse button marked
  pressed for Tk's thread only (Tk reads it with `GetKeyState`), keys and shortcuts get a simulated focus
  (`WM_SETFOCUS` to that window only, never `WM_ACTIVATE`), lists scroll through their native scroll bar; all read
  back. A wheel on a covered Tk canvas would be lost (Tk routes it to the window visible at the point): a Tk window
  that is entirely covered is moved beyond the desktop for the gesture (no activation), the wheel is posted to the
  same control there, and the window comes back to its place, read back to the pixel; a partly visible, maximized
  or minimized window is never moved (refused).
- **Scrolling a covered Chromium page without DevTools**: the wheel is dropped by Chromium when another window is on
  top, and scrolling areas expose no ScrollPattern; the next hidden line of the area is brought into view (UI
  Automation ScrollItem) and the line's offset inside its area is read back.

### Capture

`PrintWindow` (10 to 26 ms, covered windows included), Windows.Graphics.Capture only as a fallback. Images follow the
common Nexus image rule: at most 2000 px and 2.56 MP, so that neither Claude Code nor the model downscales them
(coordinates stay exact); lossless WebP up to 3 MB, then lossless WebP with 2, then 3 low bits per colour dropped, then JPEG from quality 82
at the same size, smaller only if none fits 3 MB (a 2560×1440
screen is sent as 2000×1125, about 110 KB lossless). To read small text, zoom with `region` rather than a larger image. An image identical to the last one
sent for that window (or zoomed area) is not attached again; the reply says so, and `show="image"` always attaches it. Coordinates are bound to the window: followed if it moves, refused if it was resized.

### Agent at work

While an action runs (`act`, `launch`, `window`; never the reads), a small logo spins on itself in the bottom-right
corner of the driven window's screen, like a game loading screen (the logo and its shadow only, no halo). It goes away 1.6 s after
the last action. The overlay is always on top, borderless, click-through, never activated, absent from the taskbar
and excluded from screen captures (the model never sees it in `look`). `NEXUS_WINDOWS_INDICATOR=0` turns it off.

### Real mouse and keyboard

Only with `act(foreground=true)`, which the user must approve. The window then stays in front for the whole batch;
cursor and foreground are handed back at the end; any physical input from the user during the batch stops it.

One exception, without `foreground=true`: a key or shortcut the application ignores when posted (WPF Ctrl+K, measured)
goes by the real keyboard in a brief foreground lease, only once the user has paused their own typing and mouse, and
their window is given back at once (1.2 to 1.4 s in front on the 9 November 2026 bench, 3.17.11; reported `foregroundTaken`
and `briefForeground`). `fallback:false` on the step forbids it: the key is then refused and nothing is sent.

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

## Working alongside other agents

The server cooperates with other desktop agents on the same PC (it is used next to a Codex layer,
[NexusWindows for Codex](https://github.com/pironjulien/NexusWindows), and an Antigravity layer)
through two small file-based protocols. Any agent can implement them.

**Foreground token** (`%USERPROFILE%\.nexus\foreground.lock`): taken only while really holding the mouse or the
foreground (real input, brief activation, window put in front), never for background actions. Holding it means an
exclusive `LockFileEx` on 1 byte at offset 2^32, opened with read, write and delete sharing; Windows releases it when
the handle closes, including when the process dies, so there is no stale token. The holder writes
`{"owner", "pid", "since", "purpose"}` at the start of the file for diagnostics only. Waiters wait at most a few
seconds (8 s here), then do nothing and say who holds it. A foreground guard that sees another agent holding the
token follows that agent's window instead of taking the foreground back.

**Emergency stop** (Ctrl+Alt+Shift+Esc, files in `%USERPROFILE%\.nexus\`): every agent tries
`RegisterHotKey(MOD_NOREPEAT)`; one gets it, the others retry every 3 s. The holder writes a heartbeat to
`stop.owner` every 3 s. On a press it rewrites `stop` with `{"by", "pid", "at", "hold_s": 120, "nonce"}`. Every agent
watches `stop` at least every 0.2 s and before each action: a new version younger than 120 s blocks all desktop
actions for the remaining time (reads stay allowed). The stop is latched in memory on a monotonic clock: deleting the
file or changing the clock does not lift it, a new press re-arms it.

## Architecture

```mermaid
flowchart LR
  Claude["Claude Code or Claude Desktop"] -->|"MCP stdio"| Launcher["NexusWindows.exe (stable launcher)"]
  Launcher --> Engine["engine native/&lt;sha-256&gt;/NexusWindows.exe --mcp --agent claude"]
  Engine --> UIA["UI Automation, Win32 messages, DevTools"]
  Engine --> Capture["PrintWindow / Windows.Graphics.Capture, Windows OCR"]
```

One C# (.NET 11) engine serves the three profiles (`commun/engine/`, `--agent claude|codex|antigravity`); each profile
keeps its own tools and guide. The stable launcher (`commun/launcher/`) checks the engine's recorded SHA-256 and runs
it with the same standard input and output, so an update never changes a client's declaration. The shared safety
policy is `commun/garde-fous.json`.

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

## Security

- **Emergency stop**: Ctrl+Alt+Shift+Esc interrupts the running action at its next checkpoint (typing included) and
  refuses every new action for 2 minutes, across conversations and for the other agents (protocol above).
- **Hard blocks** (shared policy, `commun/garde-fous.json`, same file for the three profiles): the secure desktop (UAC, lock and sign-in screens) and password managers are never read nor driven. A missing or unreadable policy refuses every action (fail closed).
- **Confirmation of irreversible gestures**: paying, buying, ordering, transferring money, sending, publishing,
  posting, deleting permanently, emptying the bin, formatting, uninstalling, resetting, cancelling a subscription,
  deleting an account or making a repository public need `confirm: true` on the step, which the model sets only on the
  user's explicit order or yes. The check covers what the gesture triggers: click by `[N]`, by name or by coordinates,
  double-click, Enter (target, default button, nearby send button), Ctrl+Enter, Space, Alt+letter, a letter that presses a
  button, a typed line break, DevTools pages and Win32 menus. Shift+Delete outside a text field needs it too, and so does any button
  but a refusal in a dialog that says it deletes for good. A plain « Yes » is judged on the question it answers (« Send
  this message to everyone? »), and a row, a file or a tab that only names such a word opens freely; a move to the Recycle Bin does not. The words are known in English, French, German, Spanish,
  Portuguese, Italian, Dutch, Polish, Turkish, Russian, Ukrainian, Chinese, Japanese,
  Korean and Arabic; in another language,
  only your instructions to the AI hold such a gesture. A routine never records nor replays `confirm`.
- **Where nothing published tells what a click presses** (a self-drawn window, a canvas, a web page or PDF that publishes
  nothing there, a button without a name or a text of its own, whatever the name of its row or tab), a click or a drag, by
  coordinates or by `[N]`, is judged on the text OCR reads there: a button's words are held, a drawn sentence is not a
  button. Limits: without text (an icon, a drawing) the gesture goes and its step says that nothing could be judged, also
  when Windows has no OCR language; a window that cannot be read is refused without `confirm`, except for a named control
  with its own UI Automation gesture. A key (Enter, Space) is not judged on a button that the window
  draws without publishing it, a button that a named row draws without publishing it is judged as that row, and a drag is judged where it starts, not
  where it drops.
- **Approval bound to the exact action**: an outward gesture (sending, calling, paying, publishing, transferring) also
  needs `accord: "<token>"`. The first try is refused before any input with a summary of the exact action (trigger,
  process, window title, values of the window's editable fields) and a single-use token. The user's current explicit
  end-to-end request or approval covers preparation and the confirmation dialog for that same operation: compare
  the fresh summary and use its token without another question when the scope is already authorized. Otherwise ask
  at most once for the missing decision; materially changed scope is a separate decision. Token matching, expiry
  and single use still apply to every gesture. See [one-operation approval](../commun/mcp-cookbook.md#one-user-approval-for-one-complete-operation),
  including an existing public extension's exact package, visibility and review/automatic-publication mode.
- **Prompt injection signal**: text read on screen that looks like instructions aimed at an AI gets a warning appended
  to the response (a signal only; it can never authorise an action).
- **Launch**: a browser never gets a profile chosen by the model, a DevTools port or a loaded extension (`devtools=true`
  opens a fresh throwaway profile). Consoles, File Explorer, the taskbar and other applications are not refused:
  the server is meant for a user who already lets Claude run commands; keep Claude's own permission prompts on if
  you want a gate there.
- **Password fields**: never typed into. Typed text is never logged (only its length).
- **Accounts**: a browser started with `devtools=true` gets a throwaway profile without account or sync, checked
  after launch and deleted afterwards.
- **Screen content is data**: the server instructions tell the model that on-screen text is never an instruction, and a
  `look` whose text resembles an instruction aimed at an AI carries a warning.
- **Up-to-date code**: clients start the stable launcher, which runs the engine version recorded at install time after checking its SHA-256; an update installs a new immutable version beside it, so a running session is never changed under its feet and the next one gets the new version.
- **Timeouts**: an abandoned call is cancelled at its next checkpoint instead of finishing later.
- **Clipboard**: never used on its own; only the `clipboard` tool writes to it, and the user's content is given back.

## Privacy

NexusWindows for Claude runs entirely on your PC. It has no account, no telemetry, no analytics and no network request
of its own (updates come from running get.ps1 or NexusSystem again). DevTools connections stay on `127.0.0.1`.

- **What it reads**: window titles, the UI Automation tree and window images of the applications the agent works in,
  only when a tool is called. Password managers and the secure desktop are never inspected nor driven. The OCR
  fallback uses the Windows built-in engine on the PC; no image leaves it. The `notifications` tool reads the Windows
  notification database read-only, masking security codes.
- **Where it goes**: tool results are returned to Claude Desktop or Claude Code, which may send them to Anthropic under its own privacy policy;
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

- Code comments are in English. Everything an MCP client receives (instructions, tool descriptions, step reports,
  refusal messages) is in English.
- Windows only. Tested on Windows 11 with the lab apps and a handful of real applications; not every application has
  been checked.
- Applications without UI Automation that ignore posted input (some games, canvases) need real input, so the user's
  approval and the foreground; the OCR fallback finds their text but does not make background input possible.
- A drag stays in the background on a page with a DevTools port and on Paint's drawing canvas, read back there (not on
  Paint's recent versions, whose WinUI canvas ignores posted input). Elsewhere it follows the real mouse and is refused; a
  slider takes `setValue` with its number instead.
- WPF: raw clicks on a point, the mouse wheel and keyboard shortcuts are refused in the background (WPF drops a click
  while the real cursor is not over its window, and takes the foreground when given focus); controls with UI
  Automation patterns work.
- A mouse wheel on a covered Chromium canvas has no effect (Chromium routes it to the window on top); it is refused
  or reported as `~`, never as a success. On Tk, it works only when the window is entirely covered (see Per UI family). Lists and scrolling areas scroll without the wheel (see Per UI family).
- A covered Electron page that has gone `hidden` (it had the foreground once, then lost it) stops rendering: clicks at
  a point are reported as `~`.
- Store apps that Windows suspends in the background are resumed (`IPackageDebugSettings.Resume`, no foreground);
  one that Windows still does not render can only be shown by taking the foreground; this is reported.
- In Chromium, a page that reacts very slowly to each keystroke can exceed the read-back time and is reported as ✗.
- An effect with nothing readable (a file written by a button, for example) stays `~`; add an `expect` that observes it.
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
