# NexusCompare summary

Run 2026-12-14T14:40:39.9502238Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.2

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 60/60 | 0 | 0 | 406 (289–458) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows | 5/5 | 0 | 405 (392–415) | 387–546 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 407 (406–408) | 404–426 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 468 (468–478) | 464–484 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 443 (426–459) | 398–471 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 445 (444–448) | 441–466 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows | 5/5 | 0 | 288 (288–294) | 287–306 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows | 5/5 | 0 | 288 (288–288) | 288–290 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows | 5/5 | 0 | 306 (306–306) | 287–309 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 261 (260–262) | 258–264 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 289 (289–289) | 288–290 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1514 (1513–1514) | 1513–1516 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | NexusWindows | 5/5 | 0 | 455 (439–457) | 435–470 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
