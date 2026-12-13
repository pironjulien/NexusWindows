# NexusCompare summary

Run 2026-12-13T16:19:19.5679674Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.18.13
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

## By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 50/60 | 0 | 50 | 523 (382–933) | 2 | 0/60 | 10/60 | 25/60 | 10/60 |
| Windows-MCP | 57/60 | 0 | 0 | 919 (797–2456) | 3 | 57/60 | 15/60 | 59/60 | 57/60 |
| NexusWindows | 55/60 | 0 | 20 | 590 (502–637) | 2 | 0/60 | 0/60 | 0/60 | 0/60 |

## By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| wpf-text | Cua Driver | 5/5 | 0 | 752 (751–752) | 535–753 | 2 | 0 | 0 | 0 |  |
| wpf-text | Windows-MCP | 5/5 | 0 | 3149 (3109–3159) | 3092–3164 | 3 | 5 | 5 | 5 |  |
| wpf-text | NexusWindows | 5/5 | 0 | 605 (592–612) | 575–671 | 2 | 0 | 0 | 0 |  |
| wpf-check | Cua Driver | 5/5 | 0 | 369 (353–369) | 350–372 | 2 | 0 | 0 | 0 |  |
| wpf-check | Windows-MCP | 5/5 | 0 | 888 (878–913) | 867–972 | 3 | 5 | 0 | 5 |  |
| wpf-check | NexusWindows | 5/5 | 0 | 602 (588–639) | 582–698 | 2 | 0 | 0 | 0 |  |
| wpf-list | Cua Driver | 5/5 | 0 | 466 (464–480) | 450–502 | 2 | 0 | 0 | 0 |  |
| wpf-list | Windows-MCP | 5/5 | 0 | 882 (845–910) | 845–913 | 3 | 5 | 0 | 5 |  |
| wpf-list | NexusWindows | 5/5 | 0 | 663 (636–672) | 635–706 | 2 | 0 | 0 | 0 |  |
| wpf-menu | Cua Driver | 5/5 | 0 | 304 (303–304) | 288–380 | 1 | 0 | 5 | 5 |  |
| wpf-menu | Windows-MCP | 5/5 | 0 | 1741 (1739–1751) | 1712–1915 | 5 | 5 | 0 | 5 |  |
| wpf-menu | NexusWindows | 5/5 | 0 | 589 (572–591) | 548–873 | 2 | 0 | 0 | 0 |  |
| wpf-minimized-click | Cua Driver | 5/5 | 0 | 2377 (2364–2394) | 2351–2410 | 5 | 0 | 0 | 5 |  |
| wpf-minimized-click | Windows-MCP | 5/5 | 0 | 872 (868–897) | 866–924 | 3 | 5 | 0 | 5 |  |
| wpf-minimized-click | NexusWindows | 5/5 | 0 | 609 (604–617) | 602–630 | 2 | 0 | 0 | 0 |  |
| win32-text | Cua Driver | 5/5 | 0 | 720 (715–737) | 702–764 | 2 | 0 | 0 | 0 |  |
| win32-text | Windows-MCP | 5/5 | 0 | 3015 (2969–3065) | 2954–3214 | 3 | 5 | 5 | 5 |  |
| win32-text | NexusWindows | 5/5 | 0 | 506 (501–519) | 501–538 | 2 | 0 | 0 | 0 |  |
| win32-check | Cua Driver | 5/5 | 0 | 416 (416–417) | 383–422 | 2 | 0 | 0 | 5 |  |
| win32-check | Windows-MCP | 5/5 | 0 | 774 (773–787) | 758–789 | 3 | 5 | 0 | 5 |  |
| win32-check | NexusWindows | 5/5 | 0 | 506 (489–523) | 486–621 | 2 | 0 | 0 | 0 |  |
| win32-list | Cua Driver | 5/5 | 0 | 481 (480–497) | 476–511 | 2 | 0 | 0 | 0 |  |
| win32-list | Windows-MCP | 5/5 | 0 | 757 (757–772) | 753–786 | 3 | 5 | 0 | 5 |  |
| win32-list | NexusWindows | 5/5 | 0 | 503 (502–504) | 501–519 | 2 | 0 | 0 | 0 |  |
| win32-menu | Cua Driver | 0/5 | 0 | 337 (337–339) | 322–346 | 1 | 0 | 5 | 5 |  |
| win32-menu | Windows-MCP | 5/5 | 0 | 1469 (1465–1500) | 1461–1554 | 5 | 5 | 0 | 5 |  |
| win32-menu | NexusWindows | 5/5 | 0 | 463 (453–464) | 448–464 | 2 | 0 | 0 | 0 |  |
| win32-minimized-click | Cua Driver | 5/5 | 0 | 2349 (2348–2351) | 2320–2366 | 5 | 0 | 0 | 5 |  |
| win32-minimized-click | Windows-MCP | 5/5 | 0 | 774 (768–774) | 763–800 | 3 | 5 | 0 | 5 |  |
| win32-minimized-click | NexusWindows | 5/5 | 0 | 473 (468–486) | 459–500 | 2 | 0 | 0 | 0 |  |
| notepad-type-save | Cua Driver | 0/5 | 0 | 1021 (1006–1023) | 1006–1036 | 3 | 0 | 0 | 0 |  |
| notepad-type-save | Windows-MCP | 5/5 | 0 | 2985 (2964–3029) | 2900–3030 | 4 | 5 | 5 | 5 |  |
| notepad-type-save | NexusWindows | 0/5 | 0 | 2188 (2187–2200) | 2143–2239 | 2 | 0 | 0 | 0 |  |
| calculator-add | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| calculator-add | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-toggle | Cua Driver | 5/5 | 0 | 721 (720–722) | 720–908 | 2 | 0 | 0 | 0 |  |
| settings-toggle | Windows-MCP | 2/5 | 0 | 2164 (805–2183) | 773–2308 | 2 | 2 | 0 | 4 |  |
| settings-toggle | NexusWindows | 5/5 | 0 | 654 (631–657) | 619–668 | 2 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
