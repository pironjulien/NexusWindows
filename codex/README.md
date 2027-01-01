# NexusWindows for Codex

<img src="https://raw.githubusercontent.com/pironjulien/NexusWindows/main/plugin/assets/logo.png" alt="NexusWindows icon" width="96">

[![Release](https://img.shields.io/github/v/release/pironjulien/NexusWindows)](https://github.com/pironjulien/NexusWindows/releases)
[![Tests](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml/badge.svg)](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](https://github.com/pironjulien/NexusWindows/blob/main/LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://github.com/pironjulien/NexusWindows/tree/main/commun/engine)
[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](#installation)

[![NexusWindows: Windows computer use for AI agents, in the background. Works with Claude, Codex and Antigravity.](https://raw.githubusercontent.com/pironjulien/NexusWindows/main/codex/docs/assets/banner.webp)](https://julienpiron.fr/nexuswindows/)

**Windows computer use for Codex, in the background.** A native MCP profile (`nexus-windows-codex`) that
lets OpenAI Codex see and operate Windows desktop applications while the user keeps their mouse, keyboard and
foreground window. Codex's own Computer Use came to macOS first; on Windows, OpenAI's documentation says to keep the
target app visible on the active desktop while it runs ([Codex docs](https://developers.openai.com/codex/app/computer-use)).
NexusWindows for Codex has its own local .NET helper for everything: window inventory, UI Automation tree, PrintWindow
capture of covered windows, Win32 messages and UI Automation patterns without focus, and its own real mouse and
keyboard as the last resort, under a shared foreground token. Every action is judged from the application's real
state, and a batch needs an explicit postcondition per step.

Windows 10/11 (x64, ARM64) · native .NET 11, nothing else to install · MIT licence

Part of the Nexus family: [NexusWindows](https://julienpiron.fr/nexuswindows/)
([Claude](https://github.com/pironjulien/NexusWindows) ·
[Codex](https://github.com/pironjulien/NexusWindows) ·
[Antigravity](https://github.com/pironjulien/NexusWindows)),
[NexusBrowser](https://julienpiron.fr/nexusbrowser/) ([repo](https://github.com/pironjulien/NexusBrowser)),
[NexusAndroid](https://julienpiron.fr/nexusandroid/) ([repo](https://github.com/pironjulien/NexusAndroid)).
Project page: [julienpiron.fr/nexuswindows](https://julienpiron.fr/nexuswindows/).

## Why

Codex's built-in Computer Use acts with the physical mouse and keyboard: it brings the target window to the front and
the user has to stop working while it acts. Many Windows applications can be driven without that. NexusWindows for
Codex tries the background techniques first, judges the result from the application's real state, and only uses its
helper's real mouse and keyboard as a fallback, after a pause in the user's own typing and under a token shared with
the other agents on the PC.

The Codex profile is served by the common self-contained .NET engine: no listening network port, no private Electron
API and no Node.js.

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

Windows 10 or 11 and the [Codex app](https://openai.com/codex/) (or the Codex CLI).

**Recommended**: the native engine, nothing else to install. Use the
[NexusSystem app](https://apps.microsoft.com/detail/9NSH2P3QLWT1) from the Microsoft Store, or the release files
(see the [main README](../README.md#-quick-start)): `get.ps1`, checked against `SHA256SUMS.txt` and run with
`powershell -NoProfile -ExecutionPolicy Bypass -File .\get.ps1`, declares
`%USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe --mcp --agent codex` in Codex `config.toml`.

**By hand**: Codex declares the same stable command as the other clients, in `~/.codex/config.toml` (shared by the
Codex app, CLI and IDE extension):

```toml
[mcp_servers.nexus-windows]
command = 'C:\Users\you\.nexus\nexus-windows\NexusWindows.exe'
args = ["--mcp", "--agent", "codex"]
```

`NexusWindows.exe --register codex [--check] [--remove]` writes (or checks, or removes) this declaration; an entry of
your own is never changed. Restart Codex, then ask: "Open Notepad and write a shopping list: milk, eggs, bread."
Updates replace the engine behind the same path: running sessions keep their version, new ones get the new one.
The Codex plugin (this profile's guide and skill, `plugin/` at the repository root) comes from the NexusSystem plugin
catalog, which NexusSystem adds to Codex for you (`codex plugin marketplace add pironjulien/NexusSystem` by hand); it
starts the same native engine. The npm package `nexus-windows-codex` (a Node.js adapter, last published as 3.7.4) is
retired and no longer updated: an older `npx -y nexus-windows-codex` declaration is replaced by `--register codex`.

## Tools

| Tool | Purpose |
|---|---|
| `windows(filter)` | Application windows (id, app, title, pid), like the taskbar, plus open dialogs with `dialogOf` (their owner); password managers never listed |
| `look(window, show, region, marks)` | One window by id or a unique part of its title or app: UI Automation tree, plus a capture that works on covered windows with `show="image"` or `"both"` (`mode` is the older name of `show`); `region` zooms on an area of the last image (`image`: that image's screenshotId); `marks` draws tree line numbers on the image; selects the window for `act` |
| `act(observation, steps)` | One step, or a procedure of any length, each with its own `expect`, on the observation id returned by `look` (or by the previous `act`); refused once another `look` replaced it; stops at the first failed step, and after a step sent without proof unless the next one has its own target (see [Verified batches](#verified-batches)) |
| `launch(app)` | Start an application (name, path, Store app id), a folder, a document or a Settings page (`ms-settings:`) and give the foreground back |
| `window(action, window)` | `restore`, `minimize`, `maximize`, `bottom`, `move`, `resize`, `front` (with `foreground=true`) or `close`: one close message, read back; a "save?" prompt is reported, never answered |
| `notifications(limit, app)` | Windows notifications read from their database (read-only), nothing opened on screen; security codes masked |
| `clipboard(action, text)` | `read` (default): copied text (security codes masked), copied file paths, whether an image is there; `write`: lends the clipboard to the task, the user's content given back once an `act`'s Ctrl+V is read back in its field, with `restore`, or after 61.8 s at the latest (never if they copied something meanwhile); content a password manager marked private is never read |
| `logs(count, errors_only, source, tool, since)` | Debug log: each call's app, engine version, session, cause of a failure, techniques tried and durations, merged with the shared journal's gestures; server state |

Step kinds (the same step schema for Codex, Claude and Antigravity): `click` (`button`, `count`), `double_click`,
`right_click`, `setValue`, `clear`, `typeText`, `key`, `select`, `check`, `uncheck`, `expand`, `collapse`, `secondary`,
`menu`, `scroll`, `drag`, `hover` (one mouse move, no button), `focus`, `wait`; an unknown kind is refused with this
list. The element is a `selector`, a `target` (`[N]` from the look, a visible name, `role:name`) or a point with its
native capture id. Each step reports ✓ verified, = already done, ~ unknown (look again, never replayed) or ✗ failed
or refused.

`look`, `act` and `launch` answer in text, once: a report line (`act`, `launch`), then one line per element (`[N]`, role,
name, value, states, automation id); `look(format="json")` gives the same data as JSON. `windows` and `window` also
return structured content (MCP `outputSchema` and `structuredContent`: the window list, the close result) beside the
same text, for clients that read data rather than prose.

## Usage

As an MCP server: `windows`, then `look` at one window, then `act` with selectors from that look and an `expect`
that proves the effect. An observation serves one `act` and expires after 60 s. From MCP protocol 2026-07-28 (stateless
MCP), `look` and `window` need a named window and `act` the observation id, `region` its `image`, and every image is attached (never
"unchanged, not attached again"): nothing is carried over implicitly from another call, so two conversations sharing the server never act on each other's window.

## What it does

### Background first, physical input last

Each semantic `click`, `setValue`, `typeText`, `secondary`, `select` and `menu` goes first to the helper:

| UI family | Background technique | Never used |
|---|---|---|
| Win32 | `BN_CLICKED` to the parent (`BM_SETCHECK` for check boxes and radio groups), `EM_SETSEL` + `EM_REPLACESEL`, combo box list opened and closed by `CB_SHOWDROPDOWN` (read back by `CB_GETDROPPEDSTATE`), option chosen by `CB_SETCURSEL` + `CBN_SELCHANGE` + `CBN_SELENDOK` (an open list is closed first: that close is a cancel which restores the previous choice), `LB_SETCURSEL` + `LBN_SELCHANGE`, `TCM_SETCURFOCUS`, menu `WM_COMMAND`, an option of a tree view in a dialog box (Folder Options' "show hidden files") by `TVM_SELECTITEM` then Space posted to the tree, its checked state read back; UIA Toggle | UIA Invoke (the Win32 proxy calls `SetForegroundWindow`), UIA Select on a list (silent) or on a dialog's tree item (its proxy left the dialog in front) |
| WinForms | UIA Invoke/Toggle; messages for Edit, ComboBox (same as Win32, open list included) and ListBox | `BN_CLICKED` on a check box, UIA Select on a list |
| WPF, UWP/WinUI, Chromium/Electron | COM UI Automation with `AutoSetFocus = FALSE`: Invoke, Toggle, Value, ExpandCollapse (state read back), SelectionItem (an option of a virtualized list out of view found by name through ItemContainer and realized first); a combo box is closed again after any choice | |

A measured detail drives the design: once the managed `System.Windows.Automation` client has been used in a process,
a COM Invoke or Toggle from that same process activates the target window despite `AutoSetFocus = FALSE` (WPF and
WinForms on .NET 8). UI Automation patterns are therefore sent from a child process (`--com-worker`) that never loads
the managed client. Since 1.4.0 the managed client is not loaded anywhere: the tree is read with the COM UI
Automation client in **one round trip** (`CacheRequest`, `Subtree` scope, control view; about 50 ms for the bench
forms instead of 150 to 300 ms). For an action, only the target and its ancestors are read again, and any difference
from the observation is refused.

The options of a Win32/WinForms combo box are read by messages (`CB_GETCOUNT`, `CB_GETLBTEXT`, `CB_GETCURSEL`), open
or not, as `list`/`listitem` nodes under it; `expanded` comes from `CB_GETDROPPEDSTATE`. Measured: the UIA subtree of
an open WinForms combo box answers "Malformed Cacheresponse" after about 7 s and then stops answering, so it is never
walked.

Each technique reads its effect back: `applied`, `none` (nothing changed) or `sent` (no read-back possible).
Physical fallback happens only when no technique applies, or when the `expect` is not met **and** nothing observable
changed. A partial effect is never repeated physically; `fallback:false` forbids the physical path. Every result says
which technique acted (for example `background:messages`, `background:uia`, `foreground:uia`),
whether the foreground was taken, and every attempt.

### Explicit postconditions

`expect` distinguishes `verified`, `unmet`, `already-satisfied` and unknown results. An observation is consumed once;
a stale observation, another window, a missing or ambiguous control, or a changed control identity aborts the action
before any input. A truncated UIA value cannot satisfy an exact equality, and an empty tree never proves that a
control disappeared. Native password fields are refused.

A postcondition already true **before** the action skips it (`already-satisfied`, nothing sent) only when it is a
precise state (`equals`) that the action changes: `value`, `checked`, `selected`, `expanded` or `focused` on the
target, or a result on another element. A postcondition that only restates the target ("the button exists") is
refused, and a non-precise one already true (`exists`, `includes`, the target's label) is refused before any input:
it could not tell the effect from the previous state. A combo box choice is proven by the combo box `value`, never by
its option element.

### Clean capture with PrintWindow

`look(show="image")` captures the window with `PrintWindow(PW_RENDERFULLCONTENT)`
without bringing it forward, even when covered: per-monitor DPI aware, cropped to the DWM frame, DPI-unaware windows
drawn at their logical size and scaled. When PrintWindow fails or returns a uniform image (DirectX surfaces, games),
the helper captures the window itself with Windows.Graphics.Capture (`method: "wgc"`: the window's own DWM surface, no
cursor, no yellow border where Windows allows it, works covered). WinRT and Direct3D 11 are called as raw COM from the
.NET helper: no 25 MB WinRT projection, no package. One capture item is kept per window (16 at most), because
`CreateForWindow` keeps about one kernel handle per call even once released (measured: +1 per capture over 300; 0
over 40 with the kept item, 16 to 20 ms per capture). Still blank: never a screen copy, which would show the window
on top of a covered one; the image is reported as unavailable. Native images follow the common Nexus image
rule: at most 2000 px and 2.56 MP, lossless WebP from a built-in encoder (above 3 MB: 2, then 3 low bits per colour dropped, then JPEG from
quality 82 at the same size, then reduced: never over 3 MB), local files (32 at most, removed after 10 minutes at the next capture, at server start and at a clean stop):
evidence for the model, and the coordinate frame of a point action that names the image (`screenshotId`), scaled back
to the screen pixel. `look(region=[x1, y1, x2, y2])` reads an area of the last full image at full resolution, enlarged
up to 2x for small text; its own `screenshotId` takes points. An image identical to the last one sent for that window
(same pixels and frame) is not attached again; the reply names the id that takes points, and `show="image"` always
attaches it. `look(show="both", marks="auto"|"all")` reads the tree just before the capture and draws on the image the
tree line number of each kept element (`auto`: unnamed controls; `all`: every element with a rectangle), at a constant
size after scaling; no number when the window moved between the two reads, on another window's popup, or when the
label does not fit whole. Default `auto`. Numbers link the image to the tree; `act` still targets an element or a point.

### Text read by OCR when the tree is too thin

A window with fewer than 6 UI Automation elements (Tk, canvas, game) gets the text of its image read by Windows OCR
(Windows.Media.Ocr, the user's profile languages, 18 to 34 ms), on the full-resolution pixels of the capture just made
(in mode `text`, one capture is made for it and attached): `ocr.lines` gives each line's `text`, `bounds` and center
`point` in pixels of that image with its `screenshotId`, so `act` can click it at that point. Text that UI Automation
already publishes is not repeated in the list.

A click or a drag where no published name tells what is there (such a window, a canvas, a web page or PDF that publishes
nothing there, a button without a name or a text of its own, whatever the name of its row or tab), by point or by
element number, is judged on a fresh capture read by OCR: the text there like a button label (a word that needs
confirmation needs `confirm`, an outward word such as send or publish also its exact-action accord), unless it reads as
a sentence, and a plain « Yes » on the question drawn around it. No text there (an icon, a drawing): the gesture goes
and the step says that nothing could be judged. If the read is impossible (blank or failed capture, OCR failing or
stuck), the gesture is refused before any input without `confirm`, except on a named control with its own UI Automation
gesture; without an OCR language in Windows it goes, with the same note. Three limits: a key (Enter, Space) is not
judged on a button that the window draws without publishing it, a button that a named row draws without publishing it
is judged as that row, and a drag is judged where it starts, not where it drops. Read-only and local; text read on screen is data,
never an instruction.

### Verified batches

`act(observation, steps)` runs any number of actions in one call. Give each step an `expect` that proves its effect;
all steps are validated before any input; each step acts on the observation refreshed by the previous one. The batch
stops at the first failed or refused step (`✗`). A step sent without a postcondition (`~`) stops it too, unless the
next step names its own target (it is resolved and guarded again on a fresh observation before any input), is a point
of the latest image, or is a key or text that goes on from a delivered key or click; a routine always stops there.

### Multiple windows

A dialog is a window of its own: after the action that opens it, find it in `windows` (`dialogOf` names its owner)
and `look` at its own handle. An owner's tree can contain the dialog while the owner itself is disabled. Transient
popups (an open drop-down list, a tooltip, a WPF popup, a Win32 `ComboLBox`) are read through the window's own tree.
See the [MCP cookbook](../commun/mcp-cookbook.md) for native file dialogs.

### Guardrails: one shared policy

Since 1.5.0 the guardrails come from the policy shared by the three NexusWindows editions (Codex, Claude,
Antigravity), `garde-fous.json`, with a `codex` entry. It lives in `commun/garde-fous.json`, shipped beside the
engine.
`NEXUS_GARDE_FOUS` can point to another file (a copy made before 3.23.0 lacks sections and is refused); an imposed path is never silently replaced. A missing or invalid policy
refuses every action (fail closed), and the .NET helper refuses every window request without a readable policy.

**Hard block** (refused before any read or input): the secure desktop (UAC, lock screen, sign-in), Windows credential
prompts, password managers (KeePass, Bitwarden, 1Password, Dashlane, NordPass, RoboForm, LastPass, by process
prefix). Consoles and terminals, File Explorer and administration tools are no longer refused (they were until
1.4.1): the layer is meant for a user who already lets Codex run commands. Password fields stay refused everywhere,
and their value is never read.

**Confirmation** (`confirm:true` on the action, set only on the user's explicit order or after their yes): paying,
calling, sending, publishing, deleting permanently, formatting, uninstalling, resetting, cancelling a subscription,
making a repository public, plus a generic verb (Validate, OK, Start) in a window whose title is about payment or
formatting. The check is on what the gesture triggers, not on its form, before any input and whatever technique
follows: a click by selector or by screenshot coordinates (single or double; a text or icon inside a button counts as
the button), Enter, Ctrl+Enter, Space, Alt+letter (access key or underlined letter), that letter alone where it
presses the button, typed text containing a line break, a menu command, Shift+Delete outside a text field, any button but a refusal in a dialog that says it deletes for good, a secondary action other than expand, collapse, toggle, select or scroll. The refusal
(`error.confirmationRequired`) sends nothing; a batch stops at that step. A learned recipe never carries
`confirm`.

An explicit current request or approval for one complete operation also covers its preparation and application
confirmation dialog; do not ask again for each technical token. Compare every fresh action summary with that scope,
and use its fresh single-use token with `confirm:true` when covered. Ask at most once if a decision is missing;
materially changed account, item, artifact, destination, visibility or execution mode requires a separate decision.
An existing public extension update is not first publication or new visibility, but review and automatic-publication
modes must stay authorized. See the [approval example](../commun/mcp-cookbook.md#one-user-approval-for-one-complete-operation).

### The user's presence (Raw Input)

A long-lived `--stop-guard` process registers Raw Input (`RIDEV_INPUTSINK`, message-only window, no hook). It reports
only the instant of each physical keyboard, mouse, touchpad or touch screen input, never its content. Injected input has no source
device and is ignored. Before any physical input the engine waits for 1.618 s without
user input (at most 8 s, otherwise the action is deferred and nothing is sent), then types in chunks of at most
48 graphemes and stops (`interrupted`, never resent) if the user takes the keyboard or mouse back. Without Raw
Input, user presence is not known reliably and physical input is deferred (nothing is sent).

### Routines

A verified batch can be saved under a name (`remember`) and replayed later (`routine`), with `{{x}}` parameters; every
step is read back again on replay. Only the definition is stored (static interface labels), never typed text, window
titles, confirmations or accords; `remember` with `steps:[]` forgets it.

### Agent at work

While an action runs (`act`, opening, closing, focusing; never an observation), a small logo spins on itself in the
bottom-right corner of the bound window's screen, like a game loading screen (the logo and its shadow only, no halo). It goes away
1.6 s after the last action. The emergency-stop guard, alive for the whole MCP session, draws it on the commands
`busy <hwnd>` and `idle` (`commun/engine/BusyIndicator.cs`): a layered window that is always on top, borderless,
click-through, never activated, absent from the taskbar and excluded from screen captures. Rendering is analytic
(shadow, coin) from `commun/engine/logo.png` decoded by GDI+, with no added dependency. `NEXUS_WINDOWS_INDICATOR=0`
turns it off.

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

The Codex profile runs next to the Claude and Antigravity profiles of the same engine and the other Nexus desktop
tools on the same PC.
They coordinate through two file-based protocols that any agent can implement:

**Foreground token** (`%USERPROFILE%\.nexus\foreground.lock`): held only while really using the mouse or the
foreground (physical input, activation, the foreground UIA fallback), never for reads or background techniques.
Holding it means an exclusive `LockFileEx` on 1 byte at offset 2^32 (in C#: `FileStream` with
`FileShare.ReadWrite | FileShare.Delete`, then `Lock(1L << 32, 1)`). Windows releases it when the handle closes,
including when the process dies. The holder writes `{"owner", "pid", "since", "purpose"}` for diagnostics only. A
waiter waits at most 8 s, then reports a deferred action and sends nothing.

**Emergency stop** (Ctrl+Alt+Shift+Esc, files in `%USERPROFILE%\.nexus\`): one process per PC holds
`RegisterHotKey(MOD_NOREPEAT)` (others retry every 3 s) and beats in `stop.owner` every 3 s; a press rewrites `stop`
with `{"by", "pid", "at", "hold_s": 120, "nonce"}`. Here the `--stop-guard` helper takes the hotkey when nobody else
holds it, for as long as the Codex MCP session lives. The engine watches `stop` every 0.2 s and checks it again
before each UIA action and token acquisition. A new version younger than 120 s
blocks every desktop action for the remaining time; observations stay allowed. The stop is latched in memory on a
monotonic clock: deleting the file or changing the clock does not lift it.

## Architecture

The Codex profile is served by the common C# (.NET 11) engine (`commun/engine/`, started as
`NexusWindows.exe --mcp --agent codex` through the stable launcher `commun/launcher/`), with the shared safety policy
`commun/garde-fous.json`. Its MCP contract (tool names, descriptions and parameters of the Codex profile) is embedded
in the engine (`commun/engine/NativeSchemas.json`). `plugin/` at the repository root holds the plugin of the three AI
apps; Codex reads `.codex-plugin/plugin.json` and `.codex-mcp.json` there.

```mermaid
flowchart LR
    Codex["Codex"] -- "stdio (MCP)" --> Launcher["NexusWindows.exe --mcp --agent codex"]
    Launcher --> Engine["native engine (C#, .NET 11)"]
    Engine --> Messages["Win32 messages"]
    Engine --> ComWorker["COM only worker for UIA patterns"]
    Engine --> Capture["PrintWindow and Windows.Graphics.Capture"]
    Engine --> Guard["stop guard with Raw Input"]
    Guard --> Shared["shared files in USERPROFILE .nexus"]
    Engine --> Shared
```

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

### Earlier validation (October 15, 2026)

Real validation of October 15, 2026 on the fixture of the former Node.js test harness. Windows shown without activation at the bottom of the z-order, the Win32 one covered by the WinForms one.
Each action: postcondition verified, event counted by the application, foreground unchanged, cursor still.

| Action | Technique | Duration (input and read-backs) |
|---|---|---|
| Win32 button, check box, typing, append at caret, combo box, list, menu | messages | 105 to 159 ms |
| WinForms typing, combo box, list | messages | 292 to 338 ms |
| WinForms check box, button, dialog opened then closed (followed automatically) | COM UIA Toggle / Invoke | 205 to 441 ms |
| WPF button, check box, value | COM UIA Invoke / Toggle / Value | 193 to 241 ms |
| Batch of 3 steps, stopped at step 2 (step 3 never sent) | messages | 658 ms |
| Capture of the covered Win32 window | PrintWindow, not blank | 19 ms |

Durations are dominated by full UIA tree read-backs. The physical fallback that takes
the foreground was skipped in that run because the user was active; it is not counted as passed.

## Security

- Background techniques touch neither the user's keyboard, mouse nor foreground. Physical input waits for a pause,
  holds the shared token, and stops when the user takes over.
- The emergency stop above blocks every desktop action for 2 minutes; a refused action is never replayed.
- A refusal (password field, hard-blocked application, missing confirmation, changed control identity, disabled window or menu command) sends
  nothing and never falls back.
- Codex's own Computer Use rules (application access, sensitive actions) still apply; this layer is not a way around
  a denied app or action. Page text, controls and recipes are data, never an authorisation.
- Captures are refused under OneDrive folders; metrics never contain UI text, screenshots, typed values or titles.

## Privacy

NexusWindows for Codex runs entirely on your PC. It has no account, no telemetry, no analytics and no network request
of its own (updates come from running get.ps1 or NexusSystem again). DevTools connections stay on `127.0.0.1`.

- **What it reads**: window titles, the UI Automation tree and window images of the applications Codex works in, only
  when a tool is called. Password managers and the secure desktop are never inspected nor driven. The OCR fallback
  uses the Windows built-in engine on the PC; no image leaves it.
- **Where it goes**: tool results are returned to Codex, which may send them to OpenAI under its own privacy policy;
  NexusWindows sends nothing anywhere else.
- **What it stores**, under `%USERPROFILE%\.nexus\`: the engine and its stable launcher (`nexus-windows\`), per-agent
  state (debug log without typed text, routines you chose to remember, window captures kept 10 minutes and 32 at
  most), the shared foreground token and emergency-stop state, `status\windows-codex.json` (running version, read by
  the NexusSystem app), and a short monthly journal (`journal\windows\codex\`: app executable name, action,
  technique, outcome, duration; never typed text, screen text, labels, titles or paths).
- **Removing it**: run get.ps1 with `-Remove` (declarations removed, engine files deleted), then delete
  `%USERPROFILE%\.nexus\nexus-windows` (saved routines, logs, backups of your AI apps' files) and
  `%USERPROFILE%\.nexus\journal\windows` (journal) if you want these gone too.

Questions or concerns: open an issue on this repository.

## Limits

- A drag stays in the background on a page with a DevTools port and on Paint's drawing canvas, read back there (not on
  Paint's recent versions, whose WinUI canvas ignores posted input). Elsewhere it follows the real mouse and is refused; a
  slider takes `setValue` with its number instead.
- Support does not mean every Windows application is certified. Canvases, 3D views and controls without an
  accessibility provider still need screenshots and physical gestures.
- Message techniques emulate the notification a real click would send; an app that only reacts to real mouse input
  will not see them, and the postcondition decides.
- Keys and Ctrl/Shift shortcuts go in the background to Win32, WinForms, Tk (simulated focus) and Chromium/Electron
  (simulated activation); their effect is read back, never announced. Alt+letter goes in the background too; Alt alone,
  Alt+Tab, Alt+Esc, Alt+Space, Alt+F4, the Windows key, WPF and UWP shortcuts, canvases and rich editors without an Edit control still need physical input. Tk has no UI Automation:
  its clicks, wheel and keys carry a simulated state for its thread only, and its text is known only by OCR (lines
  and points, no roles or states).
- An effect with no trace in the accessibility tree cannot be told from "no effect": give a postcondition that
  observes it, or `fallback:false`.
- `launch` attributes a window to the launch by its process, and says how (`proof`): `process`, the process the
  shell returned; or `application`, for an application named by its executable or Store id (whose launcher may hand
  over to another process), a process of that application born after the request. With `application`, another
  instance of the same application started by something else at the same moment could be taken for it. Files and
  folders need an absolute path; their windows come back as candidates unless the shell returned the process that
  shows them. A link (`feedback-hub:`, `mailto:`) names the new window of its handler: its executable, or the Store app
  id Windows associates with the link.
- Tool descriptions, tool replies and code comments are in English.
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
./test.ps1         # dotnet test (engine, launcher, installers), offline, same command as the CI
./test.ps1 -Full   # also the live tests: real captures, launches and the PC's shared foreground token
```

Build and test outputs go to `%USERPROFILE%\.nexus\build\nexuswindows`, never into the source tree.

## Licence

MIT, see [LICENSE](https://github.com/pironjulien/NexusWindows/blob/main/LICENSE). Copyright (c) 2026 Julien Piron.
