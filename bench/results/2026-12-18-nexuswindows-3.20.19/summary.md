# NexusCompare summary

Run 2026-12-18T15:58:33.7634061Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.19

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 60/60 | 0 | 20 | 293 (182–320) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| NexusWindows | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows | 5/5 | 0 | 310 (288–318) | 276–447 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 297 (291–308) | 275–338 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 312 (306–312) | 294–329 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 298 (295–326) | 295–348 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 319 (319–321) | 312–342 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows | 5/5 | 0 | 182 (178–182) | 175–184 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows | 5/5 | 0 | 175 (174–176) | 170–206 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows | 5/5 | 0 | 189 (185–208) | 182–209 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 176 (169–180) | 164–184 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 178 (175–179) | 173–190 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 652 (650–654) | 648–678 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | NexusWindows | 5/5 | 0 | 372 (310–373) | 272–402 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
