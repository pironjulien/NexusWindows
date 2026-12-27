<div align="center">

<a href="https://julienpiron.fr/nexuswindows/"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-mark.svg" width="112" alt="NexusWindows"></a>

# NexusWindows

**Your Windows desktop, driven in the background.**

Windows computer use for AI agents: your desktop apps observed through UI Automation and driven without taking your
mouse, keyboard or foreground, with every action read back. For Claude, Codex and Antigravity.

[![Tests](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml/badge.svg)](https://github.com/pironjulien/NexusWindows/actions/workflows/tests.yml)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/pironjulien/NexusWindows/badge)](https://scorecard.dev/viewer/?uri=github.com/pironjulien/NexusWindows)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/16433/badge)](https://www.bestpractices.dev/projects/16433)
[![release](https://img.shields.io/github/v/release/pironjulien/NexusWindows?style=flat-square&label=release)](https://github.com/pironjulien/NexusWindows/releases/latest)
[![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square)](#-quick-start)
[![MCP](https://img.shields.io/badge/MCP-stdio-6E56CF?style=flat-square)](commun/mcp-cookbook.md)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

[🌐 Website](https://julienpiron.fr/nexuswindows/) · [📦 Get it with NexusSystem](https://github.com/pironjulien/NexusSystem) · [▶️ Watch the video](https://media.julienpiron.fr/videos/nexuswindows.h264.mp4) · [📝 Changelog](CHANGELOG.md)

</div>

<div align="center">
<a href="https://media.julienpiron.fr/videos/nexuswindows.h264.mp4"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-video-poster.webp" width="820" alt="▶ Watch the NexusWindows video (subtitled)"></a>
<br><sub>▶ Click to watch the video · <a href="https://julienpiron.fr/nexuswindows/">more on julienpiron.fr</a></sub>
</div>

### One engine, three profiles

<table>
<tr>
<td align="center" width="33%"><a href="https://media.julienpiron.fr/videos/nexuswindows-claude.h264.mp4"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-claude-video-poster.webp" width="260" alt="▶ Watch the Claude profile video"></a><br><b>Claude</b><br><sub>Claude Code and Claude Desktop</sub><br><sub><a href="https://julienpiron.fr/nexuswindows/claude/">Page</a> · <a href="https://media.julienpiron.fr/videos/nexuswindows-claude.h264.mp4">Video</a> · <a href="claude/README.md">README</a></sub></td>
<td align="center" width="33%"><a href="https://media.julienpiron.fr/videos/nexuswindows-codex.h264.mp4"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-codex-video-poster.webp" width="260" alt="▶ Watch the Codex profile video"></a><br><b>Codex</b><br><sub>the OpenAI Codex desktop app</sub><br><sub><a href="https://julienpiron.fr/nexuswindows/codex/">Page</a> · <a href="https://media.julienpiron.fr/videos/nexuswindows-codex.h264.mp4">Video</a> · <a href="codex/README.md">README</a></sub></td>
<td align="center" width="33%"><a href="https://media.julienpiron.fr/videos/nexuswindows-antigravity.h264.mp4"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-antigravity-video-poster.webp" width="260" alt="▶ Watch the Antigravity profile video"></a><br><b>Antigravity</b><br><sub>Google Antigravity</sub><br><sub><a href="https://julienpiron.fr/nexuswindows/antigravity/">Page</a> · <a href="https://media.julienpiron.fr/videos/nexuswindows-antigravity.h264.mp4">Video</a> · <a href="agy/README.md">README</a></sub></td>
</tr>
</table>

## ✨ Why NexusWindows

<table>
<tr>
<td width="33%">🫥 <b>Background first</b><br>Win32 messages and UI Automation act without activating the window: your mouse, keyboard and foreground stay yours.</td>
<td width="33%">🔎 <b>Every effect read back</b><br>Value, state, window: an input that cannot be verified is never counted as a success.</td>
<td width="33%">✋ <b>Your yes for outward actions</b><br>Send, pay, publish, delete for good are held until you explicitly confirm.</td>
</tr>
<tr>
<td>🖱️ <b>Real mouse only if you allow it</b><br>A last resort, used only with permission and stopped as soon as you take control back.</td>
<td>⚡ <b>One native program</b><br>Self-contained C# (.NET 11), x64 and ARM64: no Python, Node.js or .NET runtime to install.</td>
<td>🤝 <b>Three AI apps, one engine</b><br>Claude, Codex and Antigravity share the same engine and safety policy.</td>
</tr>
</table>

### Measured against Cua Driver and Windows-MCP

Same 12 tasks (WPF and Win32 windows covered or minimized, Notepad, Settings), 5 rounds each, in a disposable Windows
Sandbox, each tool driven by a deterministic MCP client (no model). The apps judge every trial; low-level hooks
measure the mouse, keyboard and foreground ([method and raw data](bench/README.md)).

| | Real effect | Mouse taken | Keys injected | Foreground taken | Median time |
|---|---|---|---|---|---|
| [NexusWindows 3.25.0](bench/results/2026-12-27-nexuswindows-3.25.0/summary.md) | 60/60 | 0 | 0 | 0 | 279 ms |
| [Cua Driver 0.76.3](bench/results/2026-12-16-compare-cua-0.76.3/summary.md) | 55/60 | 0 | 10 | 20 (25 truly held) | 532 ms |
| [Windows-MCP 0.9.1](bench/results/2026-12-16-compare-windows-mcp-0.9.1/summary.md) | 51/60 | 55 | 15 | 56 (55 truly held) | 1309 ms |

Measured on 27 December 2026 for NexusWindows and on 16 December for the other two, each tool alone in its own
sandbox. NexusWindows is the only one that never touched the
mouse, keyboard or foreground, and while it reads every effect back it is faster than Cua Driver on every task except the WPF menu
(560 ms against 302). With an earlier version, 3.20.11, measured on the afternoon of 16 December on a busier PC than
that morning's runs of the other two, a WPF check box, list and menu and Notepad's type and
save took 305, 314, 318 and 647 ms against [650, 483, 318 and 1099 ms](bench/results/2026-12-16-compare-cua-0.76.3-afternoon/summary.md)
for Cua Driver, which reads nothing back and brings Notepad in front to press its keys (NexusWindows 3.20.9 on 15
December: [429, 488, 442 and 1521 ms](bench/results/2026-12-15-nexuswindows-3.20.9/summary.md)). Cua Driver
progresses (50/60 with 0.73.7; it now saves in Notepad); its Win32 menu still fails. Windows-MCP completes
most tasks by taking the real mouse and the foreground, now with 3 false successes (55/60 and 2 before); it cannot
bring Settings forward ("Failed to bring Paramètres to the foreground", 0/5).

The same bench also measures what the comparison does not ([results](bench/results/)):

- **Elevated windows**: the same tasks with NexusWindows below the apps' integrity level (an administrator tool on a PC
  with UAC): 0/24 with 3.18.16 (`Access denied`), 36/36 with 3.19.0 through its elevated helper (NexusFree installed),
  419 ms median, mouse, keyboard and foreground untouched.
- **Every Windows page**: 252 Settings pages, Control Panel applets, MMC consoles, system tools, Explorer and
  properties dialogs and common dialogs, opened, read and, for 14 of them, a setting changed, checked in the registry
  or file and put back: the [Windows pages map](docs/windows-pages.md).
- **Tasks written by others**: 21 tasks of Microsoft's [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena)
  (Settings, File Explorer, Notepad, Edge), with WAA's instructions, starting states and judges, our steps (not an
  official WAA score, which needs a model), the user typing in their own window first: NexusWindows 3.23.2 90/105
  without the mouse or keyboard, with no window truly in front, Cua Driver 0.76.3 75/105 (80/105 with the bench starting
  the apps, against 45/105 for 0.73.7; keys injected in 35, a window truly in front in 35), Windows-MCP 0.9.1 75/105 (taking the mouse in 95); no false
  success ([NexusWindows](bench/results/2026-12-22-waa-nexuswindows-3.23.2-start-user/summary.md),
  [Cua Driver and Windows-MCP](bench/results/2026-12-16-waa-cua-0.76.3-windows-mcp-0.9.1-start-user/summary.md)). NexusWindows' 15 failures are the Edge tasks: it reads an
  Edge page in front only after the user's yes, which the bench does not give (10 of those 15 pass with it). They led to
  3.20.1 to 3.20.9 ([details](bench/README.md#windowsagentarena-tasks)).
- **WindowsAgentArena with a model**: the 154 tasks with the arena's own setups, judges and 15-step limit, Claude Opus
  5.5 (effort medium) as the agent and NexusWindows 3.20.12 as its only hands, one attempt per task. 9 Chrome tasks
  never started in either mode, because the arena's setup cannot reach the Chrome of its own image (Chrome 159 ignores
  remote debugging on the default profile). They count 0 below. 12 tasks were used to tune the agent beforehand; the
  scores without them are given too. Normal mode (foreground only when no background route exists): 72.8/154
  (47.3 %), 66.0/142 without the 12; 12 false successes (the agent said done, the judge said no: 3 infeasible tasks
  declared done, 1 change claimed without reading it back, 8 where the judge disagreed with the agent: 3 judges
  that cannot pass, 4 Edge settings read back as changed, 1 flaky judge); real
  mouse in 12 tasks, keys injected in 53, another window held in front in 56. Strict background mode (never the real
  mouse, keyboard or foreground): 59.0/154 (38.3 %), 52.0/142 without the 12; 5 false successes (3 infeasible tasks
  declared done, 2 judges that cannot pass); real mouse in 1
  task (4 events Paint generates itself), no key injected, a window held in front in 26 (applications activating
  their own windows). Cost: about 41 $ and 45 $. Most failures come from NexusWindows itself (menus outside Win32, modifier
  shortcuts in the background, guards that are too strict on live windows): the
  [analysis](bench/waa-agent/failures-full.md) lists them, with the fixes they call for. Since these runs, Qt's menus
  (VLC, 3.20.14), LibreOffice's (3.20.18, submenus since 3.23.0) and VS Code's (3.23.0) are walked in the background; see
  the [changelog](CHANGELOG.md). No full run with these versions yet. These scores are not compared
  with published agents (other models, settings and runs); the [results](bench/waa-agent/results/) and the
  [harness](bench/waa-agent/README.md) are in this repository.
- **Synthetic pen** (`InjectSyntheticPointerInput`, the technique behind Cua Driver's WPF double and right clicks):
  9/10 gestures arrived, but every one moved the real cursor (673 px), hid it and took the foreground:
  not used.

## 🚀 Quick start

Windows 10 or 11, x64 or ARM64; nothing else to install (one self-contained native program, no Python, Node.js or .NET
runtime needed).

> [!TIP]
> **Let your AI install it.** NexusSystem detects your AI apps and sets up the right profile:
>
> ```text
> Install Nexus for me by following https://raw.githubusercontent.com/pironjulien/NexusSystem/main/INSTALL-AI.md
> ```

**Or the NexusSystem app** from the [Microsoft Store](https://apps.microsoft.com/detail/9NSH2P3QLWT1)
(`winget install --id 9NSH2P3QLWT1 --source msstore`).

<details>
<summary><b>Manual install (verified)</b></summary>

By hand, from the release files (no administrator rights):

```powershell
$r = 'https://github.com/pironjulien/NexusWindows/releases/latest/download'
Invoke-WebRequest "$r/get.ps1" -OutFile get.ps1
Invoke-WebRequest "$r/SHA256SUMS.txt" -OutFile SHA256SUMS.txt
(Get-FileHash get.ps1 -Algorithm SHA256).Hash    # must equal the get.ps1 line of SHA256SUMS.txt
gh attestation verify get.ps1 --repo pironjulien/NexusWindows --signer-repo pironjulien/NexusSystem   # optional: provenance
powershell -NoProfile -ExecutionPolicy Bypass -File .\get.ps1
```

get.ps1 downloads `NexusWindows-win-x64.zip` or `NexusWindows-win-arm64.zip` from the latest release, checks its
SHA-256 against `SHA256SUMS.txt`, installs the engine under `%USERPROFILE%\.nexus\nexus-windows` and declares it to
Claude Code, Claude Desktop, Codex and Antigravity when they are present. Every client starts the same stable path,
`%USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe --mcp --agent <claude|codex|antigravity>`; updates never change
it. Release files carry a build provenance attestation (`gh attestation verify <file> --repo pironjulien/NexusWindows --signer-repo pironjulien/NexusSystem`).
The Claude Desktop extension is `nexus-windows-claude.mcpb` in each release (ARM64 PCs: `nexus-windows-claude-arm64.mcpb`).

</details>

<details>
<summary><b>Updates and runtime receipts</b></summary>

For unattended maintenance of an existing installation, NexusSystem calls `get.ps1 -UpdateOnly`: it updates only
the installed engine and stable launcher, without registering or enabling clients. `-RefreshExistingProfiles`
additionally refreshes the shipped files of an already installed, active Antigravity plugin. Disabled or custom
declarations and client configuration remain unchanged. Running sessions keep their engine; new connections use
the new version. The launcher itself never downloads updates.

Each MCP session writes an atomic runtime receipt under `%USERPROFILE%\.nexus\status\runtime`, with its actual PID,
process birth, loaded executable, assembly SHA-256, version and idle/busy/stopped lifecycle. MCP initialization and
discovery expose the same identity. A receipt must be checked against the live process and its AI host before it
can establish that a particular AI uses the installed version; an installation manifest alone cannot prove this.

</details>

## ⚙️ How it works

```mermaid
flowchart LR
    A["Claude / Codex / Antigravity"] -- "stdio (MCP)" --> W["NexusWindows.exe --mcp --agent ..."]
    W -- "UI Automation, Win32" --> D["Windows apps (in the background)"]
```

One repository, one common engine, three profiles:

| Profile | Folder | For |
|---|---|---|
| Claude | [`claude/`](claude/README.md) | Claude Code and Claude Desktop |
| Codex | [`codex/`](codex/README.md) | the OpenAI Codex desktop app |
| Antigravity | [`agy/`](agy/README.md) | Google Antigravity |

For current MCP requests, native file dialogs, UTF-8 stdio and blank Chromium pages, use the shared
[MCP cookbook](commun/mcp-cookbook.md). How the engine compares with Cua Driver on the same bench is in
[`bench/README.md`](bench/README.md).

> [!IMPORTANT]
> Outward actions (send, pay, publish) and deleting for good are held for your explicit yes, in fifteen languages, and text read on screen is treated as
> data, never as instructions.

<details>
<summary><b>Repository layout</b></summary>

- `commun/engine/`: the common C# (.NET 11) engine, `NexusWindows.exe`, serving the three profiles as MCP stdio
  servers (`--mcp --agent claude|codex|antigravity`) and declaring itself to them (`--register`).
- `commun/`: the shared safety policy (`garde-fous.json`), the stable launcher (`launcher/`), the workstation
  installer of the immutable engine (`native-runtime.ps1`) and the release packaging (`package.ps1`).
- `plugin/`: the single plugin of the three AI apps (Claude Code, Codex, Antigravity), served by the native engine.
- `claude/`, `agy/`, `codex/`: each profile's documentation (and the Claude Desktop extension in `claude/`).
- `tests/`: xUnit tests of the engine, the launcher and the installers.

</details>

## 🛠️ Development

```powershell
./test.ps1    # dotnet test (xUnit) of the engine, launcher and installers; offline, same command as the CI
./test.ps1 -Full    # the same, plus the live tests: real Explorer launch, shared foreground token, capture session
```

**Before a stable promotion** (see NexusSystem's
[RELEASING.md](https://github.com/pironjulien/NexusSystem/blob/main/RELEASING.md)), `./test.ps1 -Full` must pass on a
real interactive Windows session with a GPU, at a moment nobody is using the PC (the live tests take the shared
foreground token and open real windows). The hosted CI skips those tests, so a green CI alone is not enough to
promote. Releases ship the engine compiled ahead of time (Native AOT, `commun/package.ps1`): run the suite against
that very binary, installed by `get.ps1` from a local package in a throwaway profile:

```powershell
./commun/package.ps1 -Version X.Y.Z -Out <dist> -Runtimes win-x64 -NoMcpb
$env:NEXUS_WINDOWS_PROFILE = '<empty folder>'; $env:NEXUS_WINDOWS_SOURCE = '<dist>\NexusWindows-win-x64.zip'
powershell -NoProfile -ExecutionPolicy Bypass -File ./get.ps1
./test.ps1 -Full -Engine '<empty folder>\.nexus\nexus-windows\native\<sha-256>\NexusWindows.exe'
```

`-Engine` runs the process tests (MCP over stdio, helper children) against that executable. The installers accept
both engine layouts:

- Native AOT single file (releases since 3.17.0): `NexusWindows.exe` alone holds the code;
- framework-dependent (the working-folder installation, `commun/native-runtime.ps1`, and releases up to 3.16.28):
  `NexusWindows.exe` with `NexusWindows.dll`, `.deps.json` and `.runtimeconfig.json`, all three recorded together; a
  partial set is refused.

These cases live in `LauncherTests`, `NativeRuntimeInstallerTests` and `PublicMaintenanceTests` (`get.ps1`,
`commun/native-runtime.ps1`, the stable launcher); NexusSystem's `WindowsRuntime`/`RuntimeObservation` follow the same
rule since NexusSystem 1.7.0.

Build and test outputs go to `%USERPROFILE%\.nexus\build\nexuswindows`. The three profiles were separate repositories
until 30 October 2026; those repositories have since been removed (see [CHANGELOG.md](CHANGELOG.md)).

## 🔐 Privacy & security

Everything runs on your PC. Nothing is sent anywhere by NexusWindows; screenshots, logs and routines stay under
`%USERPROFILE%\.nexus`. See [SECURITY.md](SECURITY.md) to report a vulnerability.

---

<div align="center">

### Part of the Nexus ecosystem

Your AIs (Claude, Codex, Antigravity) at work on your Windows apps, real Chrome and Android phone — in the background.

<table>
<tr>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusSystem"><img src="https://julienpiron.fr/nexussystem/assets/nexussystem-mark.svg" width="44" alt=""><br><sub><b>NexusSystem</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusWindows"><img src="https://julienpiron.fr/nexuswindows/assets/nexuswindows-mark.svg" width="44" alt=""><br><sub><b>Windows</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusBrowser"><img src="https://julienpiron.fr/nexusbrowser/assets/nexusbrowser-mark.svg" width="44" alt=""><br><sub><b>Browser</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusAndroid"><img src="https://julienpiron.fr/nexusandroid/assets/nexusandroid-mark.svg" width="44" alt=""><br><sub><b>Android</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusRelay"><img src="https://julienpiron.fr/nexusrelay/assets/nexusrelay-mark.svg" width="44" alt=""><br><sub><b>Relay</b></sub></a></td>
</tr>
<tr>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusKeypad"><img src="https://julienpiron.fr/nexuskeypad/assets/nexuskeypad-mark.svg" width="44" alt=""><br><sub><b>Keypad</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusFree"><img src="https://julienpiron.fr/nexusfree/assets/nexusfree-mark.svg" width="44" alt=""><br><sub><b>Free</b></sub></a></td>
<td align="center" width="96"><a href="https://github.com/pironjulien/NexusWpp"><img src="https://julienpiron.fr/nexuswpp/assets/nexuswpp-mark.svg" width="44" alt=""><br><sub><b>Wpp</b></sub></a></td>
</tr>
</table>

**[Get them all with NexusSystem](https://github.com/pironjulien/NexusSystem)** · [Microsoft Store](https://apps.microsoft.com/detail/9NSH2P3QLWT1) · [julienpiron.fr](https://julienpiron.fr/) · [@julienpironfr](https://x.com/julienpironfr)

<sub>Built in France 🇫🇷 by <a href="https://github.com/pironjulien">Julien Piron</a></sub>

</div>

[MIT](LICENSE) © Julien Piron
