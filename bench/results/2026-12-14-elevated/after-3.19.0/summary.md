# NexusCompare summary

Run 2026-12-13T23:16:18.6201194Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 3 rounds, in Windows Sandbox: true.
- NexusWindows (medium): nexus-windows-claude 3.19.0

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows (medium) | 36/36 | 0 | 3 | 419 (291–464) | 2 | 0/36 | 0/36 | 0/36 | 0/36 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows (medium) | 3/3 | 0 | 405 (397–1245) | 389–2085 | 2 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows (medium) | 3/3 | 0 | 424 (424–425) | 423–426 | 2 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows (medium) | 3/3 | 0 | 477 (474–479) | 470–481 | 2 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows (medium) | 3/3 | 0 | 462 (439–525) | 415–588 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows (medium) | 3/3 | 0 | 443 (436–446) | 429–448 | 2 | 0 | 0 | 0 |  |
| win32-text | NexusWindows (medium) | 3/3 | 0 | 289 (289–298) | 288–307 | 2 | 0 | 0 | 0 |  |
| win32-check | NexusWindows (medium) | 3/3 | 0 | 290 (289–300) | 287–310 | 2 | 0 | 0 | 0 |  |
| win32-list | NexusWindows (medium) | 3/3 | 0 | 291 (289–302) | 287–313 | 2 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows (medium) | 3/3 | 0 | 259 (258–260) | 257–260 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows (medium) | 3/3 | 0 | 291 (291–318) | 290–344 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows (medium) | 3/3 | 0 | 1203 (1200–1214) | 1196–1224 | 2 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows (medium) | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 3 |
| settings-toggle | NexusWindows (medium) | 3/3 | 0 | 458 (446–474) | 433–489 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
