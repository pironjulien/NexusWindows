# WindowsAgentArena tasks: summary

Tasks and judges from [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena/tree/eb220c4dcf64babefc1bfc287edda91ab04132ed) (MIT), ported to C#; the steps are ours, carried out by the deterministic driver for each tool. This is not an official WAA score, which needs a model as the agent.

| Task | WAA task | Instruction (WAA) |
|---|---|---|
| `edge-do-not-track` | [004587f8-6028-4656-94c1-681481abbc9c-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/004587f8-6028-4656-94c1-681481abbc9c-wos.json) | Can you enable the 'Do Not Track' feature in Edge to enhance my online privacy? |
| `edge-font-size-largest` | [2acd62b4-a2ab-44a7-a7e3-f5227bbd8324-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/2acd62b4-a2ab-44a7-a7e3-f5227bbd8324-wos.json) | My grandmother has been using the Edge lately and told me that the font size is way too small for her poor eyesight. Could you set the default font size to the largest for her? |
| `edge-enhanced-security` | [98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos.json) | I want Edge to warn me whenever I visit a potentially harmful or unsafe website. Can you enable this safety feature? |

## Results

Run 2026-12-14T17:59:12.1366335Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.4

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 10/15 | 0 | 10 | 13987 (12165–14761) | 19 | 0/15 | 0/15 | 15/15 | 0/15 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| edge-do-not-track | NexusWindows | 5/5 | 0 | 14829 (14779–14879) | 14742–15073 | 19 | 0 | 0 | 5 |  |
| edge-font-size-largest | NexusWindows | 0/5 | 0 | 13987 (13918–14228) | 13702–14740 | 22 | 0 | 0 | 5 |  |
| edge-enhanced-security | NexusWindows | 5/5 | 0 | 11915 (11854–12022) | 11772–12307 | 12 | 0 | 0 | 5 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
