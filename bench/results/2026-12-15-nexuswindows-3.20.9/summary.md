# NexusCompare summary

Run 2026-12-15T21:30:08.9486287Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.9

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 60/60 | 0 | 0 | 421 (291–455) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| NexusWindows | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows | 5/5 | 0 | 409 (389–425) | 377–553 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 429 (425–445) | 416–450 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 488 (487–491) | 484–495 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 442 (435–443) | 410–451 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 448 (445–467) | 443–477 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows | 5/5 | 0 | 291 (291–292) | 287–306 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows | 5/5 | 0 | 289 (288–289) | 287–297 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows | 5/5 | 0 | 306 (305–308) | 288–310 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 259 (258–260) | 257–264 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 289 (289–289) | 288–311 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1521 (1516–1526) | 1514–1531 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | NexusWindows | 5/5 | 0 | 438 (435–488) | 428–817 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
