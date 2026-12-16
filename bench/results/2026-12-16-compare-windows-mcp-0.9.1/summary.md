# NexusCompare summary

Run 2026-12-16T08:11:18.6728172Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- Windows-MCP: windows-mcp 4.2.10

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Windows-MCP | 51/60 | 3 | 0 | 1309 (824–2365) | 3 | 55/60 | 15/60 | 56/60 | 55/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| Windows-MCP | 56/60 | 55/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Windows-MCP | 5/5 | 0 | 3049 (3036–3194) | 3029–3283 | 3 | 5 | 5 | 5 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 835 (828–836) | 824–836 | 3 | 5 | 0 | 5 |  |
| wpf-list | Windows-MCP | 4/5 | 1 | 824 (823–835) | 815–943 | 3 | 5 | 0 | 5 |  |
| wpf-menu | Windows-MCP | 4/5 | 0 | 1671 (1665–1731) | 1329–1842 | 5 | 5 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 836 (826–847) | 818–1288 | 3 | 5 | 0 | 5 |  |
| win32-text | Windows-MCP | 4/5 | 1 | 2959 (2943–2976) | 2853–3016 | 3 | 5 | 5 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 747 (740–747) | 736–750 | 3 | 5 | 0 | 5 |  |
| win32-list | Windows-MCP | 4/5 | 1 | 734 (726–735) | 724–885 | 3 | 5 | 0 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1601 (1462–1616) | 1459–1731 | 5 | 5 | 0 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 741 (739–895) | 737–1092 | 3 | 5 | 0 | 5 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2869 (2864–2877) | 2849–3060 | 4 | 5 | 5 | 5 |  |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Windows-MCP | 0/5 | 0 | 2154 (2154–2154) | 2149–2203 | 2 | 0 | 0 | 1 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
