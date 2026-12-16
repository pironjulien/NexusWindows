# NexusCompare summary

Run 2026-12-16T13:27:39.5810705Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- Cua Driver: cua-driver 0.76.3

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 20/20 | 0 | 15 | 523 (418–740) | 2 | 0/20 | 5/20 | 6/20 | 1/20 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| Cua Driver | 6/20 | 10/20 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-check | Cua Driver | 5/5 | 0 | 650 (639–657) | 152–671 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 483 (482–483) | 449–498 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 318 (308–323) | 306–548 | 1 | 0 | 0 | 5 |  |
| notepad-type-save | Cua Driver | 5/5 | 0 | 1099 (949–1219) | 948–1235 | 4 | 0 | 5 | 1 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
