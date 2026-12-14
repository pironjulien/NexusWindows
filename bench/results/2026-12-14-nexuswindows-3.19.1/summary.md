# NexusCompare summary

Run 2026-12-14T00:09:47.6573308Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.19.1
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 50/60 | 0 | 50 | 491 (387–1013) | 2 | 0/60 | 11/60 | 25/60 | 10/60 |
| Windows-MCP | 55/60 | 1 | 0 | 874 (789–2373) | 3 | 57/60 | 15/60 | 59/60 | 57/60 |
| NexusWindows | 60/60 | 0 | 5 | 429 (307–474) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 783 (737–914) | 356–1011 | 2 | 0 | 0 | 0 |  |
| wpf-text | Windows-MCP | 5/5 | 0 | 3138 (3064–3144) | 3063–3171 | 3 | 5 | 5 | 5 |  |
| wpf-text | NexusWindows | 5/5 | 0 | 431 (419–436) | 408–539 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 370 (366–385) | 355–387 | 2 | 0 | 0 | 0 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 854 (847–869) | 841–874 | 3 | 5 | 0 | 5 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 427 (423–453) | 417–462 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 467 (466–468) | 449–486 | 2 | 0 | 0 | 0 |  |
| wpf-list | Windows-MCP | 5/5 | 0 | 865 (854–871) | 843–874 | 3 | 5 | 0 | 5 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 481 (473–497) | 472–503 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 304 (302–304) | 302–321 | 1 | 0 | 5 | 5 |  |
| wpf-menu | Windows-MCP | 4/5 | 0 | 1692 (1684–1693) | 1358–1694 | 5 | 5 | 0 | 5 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 461 (445–486) | 444–491 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2379 (2373–2384) | 2366–2541 | 5 | 0 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 865 (851–866) | 841–872 | 3 | 5 | 0 | 5 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 468 (457–473) | 453–489 | 2 | 0 | 0 | 0 |  |
| win32-text | Cua Driver | 5/5 | 0 | 720 (716–829) | 712–1085 | 2 | 0 | 0 | 0 |  |
| win32-text | Windows-MCP | 5/5 | 0 | 2975 (2972–3046) | 2965–3053 | 3 | 5 | 5 | 5 |  |
| win32-text | NexusWindows | 5/5 | 0 | 309 (295–312) | 293–328 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 403 (398–403) | 398–419 | 2 | 0 | 0 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 765 (760–770) | 759–775 | 3 | 5 | 0 | 5 |  |
| win32-check | NexusWindows | 5/5 | 0 | 293 (292–296) | 290–315 | 2 | 0 | 0 | 0 |  |
| win32-list | Cua Driver | 5/5 | 0 | 483 (482–484) | 463–495 | 2 | 0 | 0 | 0 |  |
| win32-list | Windows-MCP | 4/5 | 1 | 781 (772–782) | 754–893 | 3 | 5 | 0 | 5 |  |
| win32-list | NexusWindows | 5/5 | 0 | 307 (307–308) | 306–322 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 328 (322–330) | 321–340 | 1 | 0 | 5 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1465 (1465–1476) | 1460–1491 | 5 | 5 | 0 | 5 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 262 (261–264) | 261–309 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2350 (2349–2355) | 2327–2394 | 5 | 0 | 1 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 760 (758–768) | 745–773 | 3 | 5 | 0 | 5 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 295 (293–299) | 289–307 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | Cua Driver | 0/5 | 0 | 1022 (1020–1261) | 992–1341 | 3 | 0 | 0 | 0 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2970 (2876–2971) | 2869–2981 | 4 | 5 | 5 | 5 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1249 (1245–1257) | 1210–1382 | 2 | 0 | 0 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 719 (706–725) | 703–751 | 2 | 0 | 0 | 0 |  |
| settings-toggle | Windows-MCP | 2/5 | 0 | 2158 (790–2164) | 787–2208 | 2 | 2 | 0 | 4 |  |
| settings-toggle | NexusWindows | 5/5 | 0 | 475 (472–475) | 461–491 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
