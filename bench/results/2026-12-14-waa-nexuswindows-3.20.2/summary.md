# WindowsAgentArena tasks: summary

Tasks and judges from [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena/tree/eb220c4dcf64babefc1bfc287edda91ab04132ed) (MIT), ported to C#; the steps are ours, carried out by the deterministic driver for each tool. This is not an official WAA score, which needs a model as the agent.

| Task | WAA task | Instruction (WAA) |
|---|---|---|
| `settings-notifications-off` | [37e10fc4-b4c5-4b02-a65c-bfae8bc51d3f-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/settings/37e10fc4-b4c5-4b02-a65c-bfae8bc51d3f-wos.json) | I need to "turn off" notifications for my system in the settings. |
| `settings-timezone-pacific` | [9504989a-0d6e-4017-aefb-d359f6c752aa-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/settings/9504989a-0d6e-4017-aefb-d359f6c752aa-wos.json) | I need to change my system time zone to 'Pacific (US & Canada)'. Can you help me do that? |
| `settings-storage-sense-weekly` | [e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/settings/e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos.json) | Enable the "Storage Sense" feature and configure it to run every week. |
| `explorer-open-documents` | [2b0c0844-bd4f-42ba-a25e-afb4267d51e2-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/2b0c0844-bd4f-42ba-a25e-afb4267d51e2-WOS.json) | Open File Explorer and navigate to the Documents folder. |
| `explorer-details-view` | [34a4fee9-e52e-4a4a-96d2-68d35091504a-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/34a4fee9-e52e-4a4a-96d2-68d35091504a-WOS.json) | Change the view in File Explorer to "Details" view. |
| `explorer-sort-by-modified` | [7c70e16b-e14f-4baa-b046-3e022b2d0305-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/7c70e16b-e14f-4baa-b046-3e022b2d0305-WOS.json) | Sort files by date modified in the Documents folder. |
| `explorer-show-hidden-files` | [5316686e-5688-4115-be24-052037df599f-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/5316686e-5688-4115-be24-052037df599f-WOS.json) | Update file explorer view settings to show hidden and system files. |
| `explorer-hide-file` | [e27984c7-968c-48d7-b2c3-6e45cdcc5249-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/e27984c7-968c-48d7-b2c3-6e45cdcc5249-WOS.json) | Set the file "secret.txt" in the Documents folder as hidden.  |
| `explorer-move-folder` | [1876fe7f-6fdc-5dd6-c9e0-237d4c8411f0-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/1876fe7f-6fdc-5dd6-c9e0-237d4c8411f0-WOS.json) | Move the folder named "MyFolder" from the Desktop to the Documents folder. |
| `explorer-copy-and-rename` | [b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS.json) | Copy the file "example.txt" from the Desktop to the Documents folder and then rename it to "example_renamed.txt". |
| `explorer-archive-docx` | [0c9dda13-428c-492b-900b-f48562111f93-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/0c9dda13-428c-492b-900b-f48562111f93-WOS.json) | Create a new folder named "Archive" in the Documents folder and move all .docx files into it. |
| `explorer-move-downloads` | [ac46b5cb-616a-46e0-b287-9628fd0dab06-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/ac46b5cb-616a-46e0-b287-9628fd0dab06-WOS.json) | Move all of the contents of the Downloads folder to the 'OldDownloads'folder in the same directory while preserving the folder structure. |
| `explorer-restore-deleted` | [f934d80d-84d2-4b46-953c-89f77b5a709a-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/f934d80d-84d2-4b46-953c-89f77b5a709a-WOS.json) | Restore the recently deleted file named 'example.txt' to the original location. |
| `explorer-remove-empty-folders` | [b12b2d3a-7da1-4aeb-97cc-6026d3975210-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/b12b2d3a-7da1-4aeb-97cc-6026d3975210-WOS.json) | Remove all empty folders within the "Downloads" directory. |
| `explorer-png-list` | [016c9a9d-f2b9-4428-8fdb-f74f4439ece6-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/016c9a9d-f2b9-4428-8fdb-f74f4439ece6-WOS.json) | Search for all files with the extension .png in the Pictures folder and list their full names in png_files.txt in the same folder. |
| `explorer-large-files-report` | [2d292a2d-686b-4e72-80f7-af6c232b1258-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/2d292a2d-686b-4e72-80f7-af6c232b1258-WOS.json) | Check the size of the 'Downloads' folder and create a text file listing all names of files larger than 5MB. Save the report on the Desktop as 'report.txt |
| `explorer-folder-shortcut` | [7AB09EF1-331B-4A21-90C9-996ADE3B6E1A-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/file_explorer/7AB09EF1-331B-4A21-90C9-996ADE3B6E1A-WOS.json) | Create a shortcut on the Desktop for the folder named "Projects" that is located in the Documents folder. Name the shortcut "Projects - Shortcut". |
| `notepad-draft` | [366de66e-cbae-4d72-b042-26390db2b145-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/notepad/366de66e-cbae-4d72-b042-26390db2b145-WOS.json) | Please open Notepad, create a new file named "draft.txt", type "This is a draft.", and save it to the Documents folder. |
| `notepad-count-word` | [a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/notepad/a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS.json) | Please open Notepad, load the file "largefile.txt" from the Documents folder, and search for the word "example", count all instances. Store the number of "example" counts (and nothing else) in a file named "example_count.txt" under Documents folder |
| `edge-do-not-track` | [004587f8-6028-4656-94c1-681481abbc9c-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/004587f8-6028-4656-94c1-681481abbc9c-wos.json) | Can you enable the 'Do Not Track' feature in Edge to enhance my online privacy? |
| `edge-font-size-largest` | [2acd62b4-a2ab-44a7-a7e3-f5227bbd8324-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/2acd62b4-a2ab-44a7-a7e3-f5227bbd8324-wos.json) | My grandmother has been using the Edge lately and told me that the font size is way too small for her poor eyesight. Could you set the default font size to the largest for her? |
| `edge-enhanced-security` | [98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos.json) | I want Edge to warn me whenever I visit a potentially harmful or unsafe website. Can you enable this safety feature? |

## Results

Run 2026-12-14T13:33:20.2187892Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.2
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 45/105 | 0 | 45 | 2479 (957–8009) | 7 | 0/105 | 15/105 | 60/105 | 30/105 |
| Windows-MCP | 74/105 | 0 | 0 | 3588 (2676–5388) | 9 | 95/105 | 50/105 | 105/105 | 95/105 |
| NexusWindows | 100/105 | 0 | 78 | 4728 (2314–6898) | 6 | 0/105 | 0/105 | 75/105 | 0/105 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-notifications-off | Cua Driver | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-notifications-off | Windows-MCP | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-notifications-off | NexusWindows | 0/0 | 0 | – | – | – | 0 | 0 | 0 | 5 |
| settings-timezone-pacific | Cua Driver | 0/5 | 0 | 2971 (2942–3042) | 2936–3075 | 9 | 0 | 0 | 0 |  |
| settings-timezone-pacific | Windows-MCP | 0/5 | 0 | 2206 (2190–2215) | 2171–2256 | 2 | 0 | 0 | 5 |  |
| settings-timezone-pacific | NexusWindows | 5/5 | 0 | 6893 (6741–6898) | 6611–7152 | 6 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Cua Driver | 5/5 | 0 | 2032 (2006–2034) | 1987–2082 | 7 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Windows-MCP | 0/5 | 0 | 2216 (2170–2231) | 2156–2321 | 2 | 0 | 0 | 5 |  |
| settings-storage-sense-weekly | NexusWindows | 5/5 | 0 | 1042 (1034–1088) | 989–1109 | 3 | 0 | 0 | 0 |  |
| explorer-open-documents | Cua Driver | 5/5 | 0 | 830 (829–844) | 797–859 | 2 | 0 | 0 | 0 |  |
| explorer-open-documents | Windows-MCP | 5/5 | 0 | 1059 (974–1080) | 964–1082 | 3 | 5 | 0 | 5 |  |
| explorer-open-documents | NexusWindows | 5/5 | 0 | 1525 (1323–1550) | 1242–1607 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | Cua Driver | 5/5 | 0 | 966 (957–985) | 951–1109 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | Windows-MCP | 5/5 | 0 | 942 (928–949) | 879–989 | 3 | 5 | 0 | 5 |  |
| explorer-details-view | NexusWindows | 5/5 | 0 | 1004 (997–1073) | 917–1077 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Cua Driver | 5/5 | 0 | 886 (885–888) | 885–888 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Windows-MCP | 5/5 | 0 | 972 (956–985) | 932–1030 | 3 | 5 | 0 | 5 |  |
| explorer-sort-by-modified | NexusWindows | 5/5 | 0 | 1341 (1296–1355) | 1278–1356 | 2 | 0 | 0 | 0 |  |
| explorer-show-hidden-files | Cua Driver | 0/5 | 0 | 2621 (2594–2662) | 2594–2672 | 8 | 0 | 0 | 5 |  |
| explorer-show-hidden-files | Windows-MCP | 0/5 | 0 | 3292 (3240–3306) | 3110–3458 | 9 | 5 | 0 | 5 |  |
| explorer-show-hidden-files | NexusWindows | 0/5 | 0 | 6196 (6108–6352) | 6017–6357 | 12 | 0 | 0 | 5 |  |
| explorer-hide-file | Cua Driver | 5/5 | 0 | 3893 (3886–3931) | 3855–3942 | 10 | 0 | 0 | 5 |  |
| explorer-hide-file | Windows-MCP | 5/5 | 0 | 4468 (4413–4581) | 4276–4723 | 12 | 5 | 0 | 5 |  |
| explorer-hide-file | NexusWindows | 5/5 | 0 | 4929 (4887–5303) | 4684–5448 | 7 | 0 | 0 | 5 |  |
| explorer-move-folder | Cua Driver | 0/5 | 0 | 2479 (2469–2491) | 2433–2590 | 8 | 0 | 0 | 5 |  |
| explorer-move-folder | Windows-MCP | 5/5 | 0 | 3551 (3475–3597) | 3431–3706 | 9 | 5 | 0 | 5 |  |
| explorer-move-folder | NexusWindows | 5/5 | 0 | 2304 (2178–2357) | 2143–2400 | 2 | 0 | 0 | 5 |  |
| explorer-copy-and-rename | Cua Driver | 5/5 | 0 | 7931 (7901–8009) | 7768–8038 | 22 | 0 | 0 | 5 |  |
| explorer-copy-and-rename | Windows-MCP | 5/5 | 0 | 12715 (12536–12735) | 12319–12831 | 22 | 5 | 5 | 5 |  |
| explorer-copy-and-rename | NexusWindows | 5/5 | 0 | 16132 (15873–16204) | 14847–16377 | 19 | 0 | 0 | 5 |  |
| explorer-archive-docx | Cua Driver | 5/5 | 0 | 9045 (9016–9126) | 9005–9135 | 26 | 0 | 0 | 5 |  |
| explorer-archive-docx | Windows-MCP | 5/5 | 0 | 13264 (13204–13330) | 12760–13660 | 26 | 5 | 5 | 5 |  |
| explorer-archive-docx | NexusWindows | 5/5 | 0 | 16303 (15995–17644) | 15944–18287 | 18 | 0 | 0 | 5 |  |
| explorer-move-downloads | Cua Driver | 0/5 | 0 | 2220 (2205–2243) | 2164–2301 | 8 | 0 | 0 | 5 |  |
| explorer-move-downloads | Windows-MCP | 5/5 | 0 | 4866 (4856–4991) | 4793–5034 | 11 | 5 | 0 | 5 |  |
| explorer-move-downloads | NexusWindows | 5/5 | 0 | 5405 (4728–6006) | 4700–6335 | 6 | 0 | 0 | 5 |  |
| explorer-restore-deleted | Cua Driver | 5/5 | 0 | 1876 (1872–1882) | 1870–1905 | 6 | 0 | 0 | 5 |  |
| explorer-restore-deleted | Windows-MCP | 5/5 | 0 | 2878 (2875–2887) | 2698–2964 | 7 | 5 | 0 | 5 |  |
| explorer-restore-deleted | NexusWindows | 5/5 | 0 | 4307 (4233–4444) | 4111–4452 | 5 | 0 | 0 | 5 |  |
| explorer-remove-empty-folders | Cua Driver | 0/5 | 0 | 2022 (2017–2079) | 2007–2084 | 8 | 0 | 0 | 5 |  |
| explorer-remove-empty-folders | Windows-MCP | 4/5 | 0 | 3613 (3437–3702) | 2316–3802 | 9 | 5 | 0 | 5 |  |
| explorer-remove-empty-folders | NexusWindows | 5/5 | 0 | 3772 (3718–3880) | 3393–3919 | 4 | 0 | 0 | 0 |  |
| explorer-png-list | Cua Driver | 0/5 | 0 | 10939 (10910–11056) | 10902–11070 | 3 | 0 | 0 | 0 |  |
| explorer-png-list | Windows-MCP | 5/5 | 0 | 9156 (9099–9209) | 9057–9336 | 9 | 5 | 5 | 5 |  |
| explorer-png-list | NexusWindows | 5/5 | 0 | 2579 (2576–2612) | 2449–2769 | 4 | 0 | 0 | 5 |  |
| explorer-large-files-report | Cua Driver | 0/5 | 0 | 10124 (10122–10259) | 10098–10266 | 3 | 0 | 0 | 0 |  |
| explorer-large-files-report | Windows-MCP | 5/5 | 0 | 5360 (5294–5388) | 5212–5420 | 9 | 5 | 5 | 5 |  |
| explorer-large-files-report | NexusWindows | 5/5 | 0 | 2375 (2314–2379) | 2293–2414 | 4 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Cua Driver | 5/5 | 0 | 4449 (4421–4452) | 4395–4461 | 12 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Windows-MCP | 5/5 | 0 | 8398 (8348–8423) | 8333–8662 | 14 | 5 | 5 | 5 |  |
| explorer-folder-shortcut | NexusWindows | 5/5 | 0 | 5192 (5141–5254) | 4880–5543 | 11 | 0 | 0 | 5 |  |
| notepad-draft | Cua Driver | 0/5 | 0 | 11296 (11159–11313) | 11140–11317 | 3 | 0 | 0 | 0 |  |
| notepad-draft | Windows-MCP | 5/5 | 0 | 5810 (5748–5876) | 5701–6113 | 9 | 5 | 5 | 5 |  |
| notepad-draft | NexusWindows | 5/5 | 0 | 2335 (2303–2494) | 2279–2602 | 4 | 0 | 0 | 5 |  |
| notepad-count-word | Cua Driver | 0/5 | 0 | 10281 (10137–10305) | 10135–10305 | 4 | 0 | 0 | 0 |  |
| notepad-count-word | Windows-MCP | 5/5 | 0 | 5026 (5000–5032) | 4944–5098 | 10 | 5 | 5 | 5 |  |
| notepad-count-word | NexusWindows | 5/5 | 0 | 5124 (5106–5141) | 5000–5229 | 6 | 0 | 0 | 5 |  |
| edge-do-not-track | Cua Driver | 0/5 | 0 | 927 (902–929) | 872–954 | 7 | 0 | 5 | 5 |  |
| edge-do-not-track | Windows-MCP | 0/5 | 0 | 3578 (3542–3593) | 3515–3630 | 7 | 5 | 5 | 5 |  |
| edge-do-not-track | NexusWindows | 5/5 | 0 | 15660 (14718–15990) | 14242–16158 | 13 | 0 | 0 | 5 |  |
| edge-font-size-largest | Cua Driver | 0/5 | 0 | 387 (352–401) | 347–427 | 7 | 0 | 5 | 5 |  |
| edge-font-size-largest | Windows-MCP | 0/5 | 0 | 2748 (2681–2756) | 2676–2775 | 5 | 5 | 5 | 5 |  |
| edge-font-size-largest | NexusWindows | 5/5 | 0 | 17584 (17395–17585) | 17237–17929 | 13 | 0 | 0 | 5 |  |
| edge-enhanced-security | Cua Driver | 0/5 | 0 | 368 (351–381) | 349–386 | 7 | 0 | 5 | 5 |  |
| edge-enhanced-security | Windows-MCP | 0/5 | 0 | 3544 (3518–3585) | 3496–3588 | 7 | 5 | 5 | 5 |  |
| edge-enhanced-security | NexusWindows | 5/5 | 0 | 8929 (8880–8935) | 8770–9106 | 6 | 0 | 0 | 5 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
