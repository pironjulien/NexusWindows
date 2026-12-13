# NexusCompare summary

Run 2026-12-13T23:18:28.1766587Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.19.0
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 50/60 | 0 | 50 | 561 (400–1024) | 2 | 0/60 | 12/60 | 25/60 | 10/60 |
| Windows-MCP | 56/60 | 1 | 0 | 1032 (848–2378) | 3 | 57/60 | 15/60 | 59/60 | 57/60 |
| NexusWindows | 60/60 | 0 | 5 | 432 (302–474) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 863 (753–959) | 323–1070 | 2 | 0 | 0 | 0 |  |
| wpf-text | Windows-MCP | 5/5 | 0 | 3094 (3092–3150) | 3045–3172 | 3 | 5 | 5 | 5 |  |
| wpf-text | NexusWindows | 5/5 | 0 | 430 (428–432) | 424–514 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 371 (369–371) | 356–386 | 2 | 0 | 0 | 0 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 863 (860–866) | 850–868 | 3 | 5 | 0 | 5 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 431 (430–437) | 416–456 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 466 (453–481) | 447–483 | 2 | 0 | 0 | 0 |  |
| wpf-list | Windows-MCP | 5/5 | 0 | 854 (852–867) | 835–942 | 3 | 5 | 0 | 5 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 498 (491–501) | 478–511 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 313 (311–362) | 308–471 | 1 | 0 | 5 | 5 |  |
| wpf-menu | Windows-MCP | 5/5 | 0 | 1720 (1709–1724) | 1696–1799 | 5 | 5 | 0 | 5 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 473 (449–473) | 438–483 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2369 (2368–2434) | 2368–2815 | 5 | 0 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 943 (866–1029) | 843–1035 | 3 | 5 | 0 | 5 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 451 (447–465) | 432–485 | 2 | 0 | 0 | 0 |  |
| win32-text | Cua Driver | 5/5 | 0 | 750 (732–912) | 705–1121 | 2 | 0 | 0 | 0 |  |
| win32-text | Windows-MCP | 5/5 | 0 | 2985 (2954–3053) | 2952–3071 | 3 | 5 | 5 | 5 |  |
| win32-text | NexusWindows | 5/5 | 0 | 293 (291–293) | 289–308 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 403 (399–403) | 386–405 | 2 | 0 | 0 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 747 (741–767) | 738–773 | 3 | 5 | 0 | 5 |  |
| win32-check | NexusWindows | 5/5 | 0 | 294 (292–294) | 290–324 | 2 | 0 | 0 | 0 |  |
| win32-list | Cua Driver | 5/5 | 0 | 467 (465–481) | 460–498 | 2 | 0 | 0 | 0 |  |
| win32-list | Windows-MCP | 4/5 | 1 | 756 (754–758) | 751–852 | 3 | 5 | 0 | 5 |  |
| win32-list | NexusWindows | 5/5 | 0 | 308 (307–310) | 305–549 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 331 (330–400) | 329–623 | 1 | 0 | 5 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1496 (1454–1497) | 1454–1646 | 5 | 5 | 0 | 5 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 266 (264–266) | 263–345 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2366 (2358–2419) | 2339–2576 | 5 | 0 | 2 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 889 (778–1013) | 756–1127 | 3 | 5 | 0 | 5 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 294 (293–306) | 291–308 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | Cua Driver | 0/5 | 0 | 1025 (1024–1167) | 1007–1468 | 3 | 0 | 0 | 0 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2964 (2867–2983) | 2862–2984 | 4 | 5 | 5 | 5 |  |
| notepad-type-save | NexusWindows | 5/5 | 0 | 1287 (1251–1424) | 1222–1436 | 2 | 0 | 0 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 721 (709–736) | 701–782 | 2 | 0 | 0 | 0 |  |
| settings-toggle | Windows-MCP | 2/5 | 0 | 2160 (789–2163) | 787–2217 | 2 | 2 | 0 | 4 |  |
| settings-toggle | NexusWindows | 5/5 | 0 | 466 (460–473) | 456–486 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
