# NexusCompare summary

Run 2026-12-18T18:59:03.0930252Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.20

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 60/60 | 0 | 20 | 274 (171–296) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| NexusWindows | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows | 5/5 | 0 | 275 (265–288) | 257–384 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 284 (276–287) | 272–299 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 292 (289–294) | 283–301 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 286 (286–290) | 263–295 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 303 (297–313) | 283–315 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows | 5/5 | 0 | 173 (170–182) | 167–182 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows | 5/5 | 0 | 166 (166–167) | 164–168 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows | 5/5 | 0 | 175 (175–175) | 173–176 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 162 (162–165) | 160–171 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 165 (164–167) | 163–172 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 631 (629–632) | 625–636 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | NexusWindows | 5/5 | 0 | 297 (280–361) | 269–372 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
