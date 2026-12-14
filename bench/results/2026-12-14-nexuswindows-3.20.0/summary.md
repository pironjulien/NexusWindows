# NexusCompare summary

Run 2026-12-14T00:30:42.3090497Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.0
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 50/60 | 0 | 50 | 511 (397–1027) | 2 | 0/60 | 12/60 | 25/60 | 10/60 |
| Windows-MCP | 55/60 | 2 | 0 | 1099 (837–2376) | 3 | 57/60 | 15/60 | 59/60 | 57/60 |
| NexusWindows | 60/60 | 0 | 0 | 436 (308–470) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 740 (724–1040) | 333–1071 | 2 | 0 | 0 | 0 |  |
| wpf-text | Windows-MCP | 5/5 | 0 | 3108 (3061–3152) | 3050–3162 | 3 | 5 | 5 | 5 |  |
| wpf-text | NexusWindows | 5/5 | 0 | 427 (422–435) | 414–546 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 384 (371–385) | 355–387 | 2 | 0 | 0 | 0 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 865 (865–866) | 838–873 | 3 | 5 | 0 | 5 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 456 (436–459) | 408–465 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 468 (467–468) | 450–483 | 2 | 0 | 0 | 0 |  |
| wpf-list | Windows-MCP | 5/5 | 0 | 868 (850–886) | 846–1244 | 3 | 5 | 0 | 5 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 495 (491–497) | 474–539 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 310 (294–358) | 294–524 | 1 | 0 | 5 | 5 |  |
| wpf-menu | Windows-MCP | 5/5 | 0 | 1709 (1706–1715) | 1688–1825 | 5 | 5 | 0 | 5 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 469 (456–524) | 434–827 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2426 (2387–2490) | 2369–2752 | 5 | 0 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 856 (839–1090) | 833–1107 | 3 | 5 | 0 | 5 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 452 (446–462) | 437–476 | 2 | 0 | 0 | 0 |  |
| win32-text | Cua Driver | 5/5 | 0 | 753 (726–907) | 723–1200 | 2 | 0 | 0 | 0 |  |
| win32-text | Windows-MCP | 5/5 | 0 | 2959 (2950–3045) | 2940–3056 | 3 | 5 | 5 | 5 |  |
| win32-text | NexusWindows | 5/5 | 0 | 300 (295–313) | 294–313 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 417 (401–418) | 400–419 | 2 | 0 | 0 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 762 (761–762) | 739–772 | 3 | 5 | 0 | 5 |  |
| win32-check | NexusWindows | 5/5 | 0 | 299 (295–307) | 293–309 | 2 | 0 | 0 | 0 |  |
| win32-list | Cua Driver | 5/5 | 0 | 484 (481–497) | 481–497 | 2 | 0 | 0 | 0 |  |
| win32-list | Windows-MCP | 3/5 | 2 | 776 (776–892) | 775–997 | 3 | 5 | 0 | 5 |  |
| win32-list | NexusWindows | 5/5 | 0 | 309 (308–311) | 308–324 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 334 (330–337) | 325–358 | 1 | 0 | 5 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1480 (1479–1492) | 1478–1525 | 5 | 5 | 0 | 5 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 279 (261–290) | 258–448 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2345 (2335–2362) | 2325–2667 | 5 | 0 | 2 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 773 (770–823) | 756–977 | 3 | 5 | 0 | 5 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 292 (291–297) | 290–309 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | Cua Driver | 0/5 | 0 | 1023 (1022–1041) | 955–1266 | 3 | 0 | 0 | 0 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2988 (2897–3002) | 2887–3246 | 4 | 5 | 5 | 5 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1556 (1556–1557) | 1532–1581 | 2 | 0 | 0 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 709 (708–725) | 706–753 | 2 | 0 | 0 | 0 |  |
| settings-toggle | Windows-MCP | 2/5 | 0 | 2159 (805–2161) | 789–2205 | 2 | 2 | 0 | 4 |  |
| settings-toggle | NexusWindows | 5/5 | 0 | 465 (465–467) | 460–471 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
