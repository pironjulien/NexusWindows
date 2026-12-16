# NexusCompare summary

Run 2026-12-16T08:07:29.5574161Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- Cua Driver: cua-driver 0.76.3

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 55/60 | 0 | 45 | 532 (417–1148) | 2 | 0/60 | 10/60 | 20/60 | 11/60 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| Cua Driver | 20/60 | 25/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 772 (753–901) | 136–933 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 372 (371–378) | 350–411 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 467 (449–467) | 447–477 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 302 (295–303) | 280–308 | 1 | 0 | 0 | 5 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2394 (2366–2414) | 2365–2496 | 5 | 0 | 0 | 5 |  |
| win32-text | Cua Driver | 5/5 | 0 | 1005 (934–1011) | 737–1084 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 400 (385–419) | 385–422 | 2 | 0 | 0 | 5 |  |
| win32-list | Cua Driver | 5/5 | 0 | 470 (466–481) | 464–497 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 465 (433–474) | 327–566 | 1 | 0 | 5 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2448 (2408–2478) | 2373–2480 | 5 | 0 | 0 | 5 |  |
| notepad-type-save | Cua Driver | 5/5 | 0 | 1387 (1371–1411) | 1341–1435 | 4 | 0 | 5 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 709 (707–768) | 700–770 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
