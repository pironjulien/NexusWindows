# NexusCompare summary

Run 2026-12-13T16:55:55.6124608Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.18.16
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 50/60 | 0 | 50 | 538 (397–830) | 2 | 0/60 | 10/60 | 25/60 | 10/60 |
| Windows-MCP | 57/60 | 0 | 0 | 883 (816–2385) | 3 | 57/60 | 15/60 | 59/60 | 57/60 |
| NexusWindows | 60/60 | 0 | 5 | 428 (313–482) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 740 (732–754) | 574–765 | 2 | 0 | 0 | 0 |  |
| wpf-text | Windows-MCP | 5/5 | 0 | 3147 (3075–3193) | 3073–3224 | 3 | 5 | 5 | 5 |  |
| wpf-text | NexusWindows | 5/5 | 0 | 431 (419–446) | 412–497 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 370 (370–370) | 368–384 | 2 | 0 | 0 | 0 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 882 (882–883) | 866–885 | 3 | 5 | 0 | 5 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 425 (425–431) | 420–459 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 465 (464–465) | 449–466 | 2 | 0 | 0 | 0 |  |
| wpf-list | Windows-MCP | 5/5 | 0 | 866 (854–878) | 847–878 | 3 | 5 | 0 | 5 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 514 (496–525) | 489–531 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 306 (302–306) | 291–329 | 1 | 0 | 5 | 5 |  |
| wpf-menu | Windows-MCP | 5/5 | 0 | 1719 (1698–1736) | 1695–1747 | 5 | 5 | 0 | 5 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 463 (461–478) | 440–506 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2379 (2365–2381) | 2363–2386 | 5 | 0 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 881 (868–881) | 866–882 | 3 | 5 | 0 | 5 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 465 (457–470) | 457–497 | 2 | 0 | 0 | 0 |  |
| win32-text | Cua Driver | 5/5 | 0 | 716 (704–719) | 703–735 | 2 | 0 | 0 | 0 |  |
| win32-text | Windows-MCP | 5/5 | 0 | 3002 (2967–3044) | 2960–3049 | 3 | 5 | 5 | 5 |  |
| win32-text | NexusWindows | 5/5 | 0 | 313 (310–313) | 295–329 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 417 (402–417) | 401–418 | 2 | 0 | 0 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 773 (772–776) | 765–806 | 3 | 5 | 0 | 5 |  |
| win32-check | NexusWindows | 5/5 | 0 | 311 (307–312) | 296–331 | 2 | 0 | 0 | 0 |  |
| win32-list | Cua Driver | 5/5 | 0 | 476 (466–483) | 466–501 | 2 | 0 | 0 | 0 |  |
| win32-list | Windows-MCP | 5/5 | 0 | 779 (775–785) | 758–818 | 3 | 5 | 0 | 5 |  |
| win32-list | NexusWindows | 5/5 | 0 | 315 (314–323) | 310–328 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 327 (327–330) | 325–336 | 1 | 0 | 5 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1489 (1472–1492) | 1460–1542 | 5 | 5 | 0 | 5 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 280 (264–281) | 261–284 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2363 (2348–2379) | 2340–2388 | 5 | 0 | 0 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 780 (778–795) | 762–873 | 3 | 5 | 0 | 5 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 309 (296–330) | 293–333 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | Cua Driver | 0/5 | 0 | 1029 (1025–1031) | 1022–1041 | 3 | 0 | 0 | 0 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2981 (2889–2994) | 2884–2994 | 4 | 5 | 5 | 5 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1238 (1223–1243) | 1222–1248 | 2 | 0 | 0 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 721 (705–723) | 699–766 | 2 | 0 | 0 | 0 |  |
| settings-toggle | Windows-MCP | 2/5 | 0 | 2167 (809–2176) | 786–2219 | 2 | 2 | 0 | 4 |  |
| settings-toggle | NexusWindows | 5/5 | 0 | 480 (479–489) | 470–512 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
