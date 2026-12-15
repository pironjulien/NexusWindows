# NexusCompare summary

Run 2026-12-15T16:22:05.3049752Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.7

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 60/60 | 0 | 0 | 411 (290–446) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| NexusWindows | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows | 5/5 | 0 | 407 (395–410) | 391–566 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 426 (411–426) | 411–439 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 470 (467–488) | 458–504 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 440 (427–446) | 421–476 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 444 (441–447) | 441–449 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows | 5/5 | 0 | 290 (289–291) | 287–291 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows | 5/5 | 0 | 289 (289–289) | 287–290 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows | 5/5 | 0 | 305 (288–306) | 288–310 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 258 (257–263) | 255–279 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 290 (290–291) | 290–291 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1513 (1512–1514) | 1510–1522 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | NexusWindows | 5/5 | 0 | 435 (431–439) | 427–471 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
