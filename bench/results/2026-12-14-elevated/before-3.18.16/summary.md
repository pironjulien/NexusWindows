# NexusCompare summary

Run 2026-12-13T21:13:39.0433818Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 2 rounds, in Windows Sandbox: true.
- NexusWindows (medium): nexus-windows-claude 3.18.16

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows (medium) | 0/24 | 0 | 0 | 1 (1–1) | 1 | 0/24 | 0/24 | 1/24 | 0/24 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | NexusWindows (medium) | 0/2 | 0 | 8 (4–11) | 1–14 | 1 | 0 | 0 | 0 |  |
| wpf-check | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| wpf-list | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| wpf-menu | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| wpf-minimized-click | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 1 |  |
| win32-text | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| win32-check | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| win32-list | NexusWindows (medium) | 0/2 | 0 | 2 (1–2) | 1–2 | 1 | 0 | 0 | 0 |  |
| win32-menu | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| win32-minimized-click | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |
| notepad-type-save | NexusWindows (medium) | 0/2 | 0 | 2 (1–2) | 1–2 | 1 | 0 | 0 | 0 |  |
| calculator-add | NexusWindows (medium) | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 2 |
| settings-toggle | NexusWindows (medium) | 0/2 | 0 | 1 (1–1) | 1–1 | 1 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
