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
| `edge-duckduckgo` | [5b46f4a4-1a78-4860-ad92-76e051fa7efc-wos](https://github.com/microsoft/WindowsAgentArena/blob/eb220c4dcf64babefc1bfc287edda91ab04132ed/src/win-arena-container/client/evaluation_examples_windows/examples/msedge/5b46f4a4-1a78-4860-ad92-76e051fa7efc-wos.json) | Can you make DuckDuckGo the main search thingy when I look stuff up on the internet? |

## Results

Run 2026-12-14T09:30:26.8730289Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.0
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Windows-MCP | 75/101 | 0 | 0 | 3607 (2275–5381) | 9 | 90/101 | 45/101 | 101/101 | 90/101 |
| Cua Driver | 46/101 | 0 | 46 | 2496 (1756–7953) | 6 | 0/101 | 10/101 | 55/101 | 28/101 |
| NexusWindows | 65/101 | 0 | 52 | 4518 (2215–5873) | 6 | 0/101 | 5/101 | 65/101 | 25/101 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-timezone-pacific | Windows-MCP | 0/5 | 0 | 2187 (2170–2213) | 2166–2229 | 2 | 0 | 0 | 5 |  |
| settings-timezone-pacific | Cua Driver | 0/5 | 0 | 2855 (2825–2882) | 2813–3006 | 10 | 0 | 0 | 0 |  |
| settings-timezone-pacific | NexusWindows | 0/5 | 0 | 910 (905–994) | 886–1029 | 4 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Windows-MCP | 0/5 | 0 | 2217 (2183–2226) | 2167–2232 | 2 | 0 | 0 | 5 |  |
| settings-storage-sense-weekly | Cua Driver | 5/5 | 0 | 2007 (2003–2017) | 2003–2040 | 7 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | NexusWindows | 5/5 | 0 | 947 (943–959) | 903–996 | 3 | 0 | 0 | 0 |  |
| explorer-open-documents | Windows-MCP | 5/5 | 0 | 1049 (962–1070) | 922–1097 | 3 | 5 | 0 | 5 |  |
| explorer-open-documents | Cua Driver | 5/5 | 0 | 827 (827–831) | 826–844 | 2 | 0 | 0 | 0 |  |
| explorer-open-documents | NexusWindows | 0/5 | 0 | 4652 (4589–5153) | 4297–5186 | 6 | 0 | 0 | 0 |  |
| explorer-details-view | Windows-MCP | 5/5 | 0 | 967 (895–970) | 870–970 | 3 | 5 | 0 | 5 |  |
| explorer-details-view | Cua Driver | 5/5 | 0 | 949 (949–966) | 932–1005 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | NexusWindows | 5/5 | 0 | 892 (892–981) | 885–985 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Windows-MCP | 5/5 | 0 | 947 (922–975) | 911–1019 | 3 | 5 | 0 | 5 |  |
| explorer-sort-by-modified | Cua Driver | 5/5 | 0 | 871 (870–885) | 869–932 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | NexusWindows | 0/5 | 0 | 4057 (3949–4058) | 3948–4060 | 6 | 0 | 0 | 0 |  |
| explorer-show-hidden-files | Windows-MCP | 0/5 | 0 | 3234 (3065–3297) | 3010–3369 | 9 | 5 | 0 | 5 |  |
| explorer-show-hidden-files | Cua Driver | 0/5 | 0 | 2619 (2609–2643) | 2569–2667 | 8 | 0 | 0 | 5 |  |
| explorer-show-hidden-files | NexusWindows | 0/5 | 0 | 6616 (6539–6900) | 6500–7397 | 12 | 0 | 0 | 5 |  |
| explorer-hide-file | Windows-MCP | 5/5 | 0 | 4431 (4366–4455) | 4228–4550 | 12 | 5 | 0 | 5 |  |
| explorer-hide-file | Cua Driver | 5/5 | 0 | 3843 (3807–3865) | 3797–3918 | 10 | 0 | 0 | 5 |  |
| explorer-hide-file | NexusWindows | 5/5 | 0 | 5097 (4819–5157) | 4747–5169 | 7 | 0 | 0 | 5 |  |
| explorer-move-folder | Windows-MCP | 5/5 | 0 | 3534 (3455–3607) | 3442–3739 | 9 | 5 | 0 | 5 |  |
| explorer-move-folder | Cua Driver | 0/5 | 0 | 2457 (2434–2475) | 2384–2496 | 8 | 0 | 0 | 5 |  |
| explorer-move-folder | NexusWindows | 0/5 | 0 | 4019 (3940–4149) | 3929–4571 | 6 | 0 | 0 | 0 |  |
| explorer-copy-and-rename | Windows-MCP | 5/5 | 0 | 12674 (12318–12706) | 12267–12784 | 22 | 5 | 5 | 5 |  |
| explorer-copy-and-rename | Cua Driver | 5/5 | 0 | 7837 (7742–7846) | 7648–7953 | 22 | 0 | 0 | 5 |  |
| explorer-copy-and-rename | NexusWindows | 5/5 | 0 | 15976 (15668–16388) | 15635–16747 | 17 | 0 | 5 | 5 |  |
| explorer-archive-docx | Windows-MCP | 5/5 | 0 | 13240 (13200–13254) | 12631–13489 | 26 | 5 | 5 | 5 |  |
| explorer-archive-docx | Cua Driver | 5/5 | 0 | 9035 (8986–9069) | 8984–9166 | 26 | 0 | 0 | 5 |  |
| explorer-archive-docx | NexusWindows | 5/5 | 0 | 16511 (16371–16513) | 16138–17075 | 21 | 0 | 0 | 5 |  |
| explorer-move-downloads | Windows-MCP | 5/5 | 0 | 4921 (4831–4946) | 4656–5049 | 11 | 5 | 0 | 5 |  |
| explorer-move-downloads | Cua Driver | 0/5 | 0 | 2215 (2195–2217) | 2171–2235 | 8 | 0 | 0 | 5 |  |
| explorer-move-downloads | NexusWindows | 5/5 | 0 | 5911 (4994–6007) | 4804–6082 | 6 | 0 | 0 | 5 |  |
| explorer-restore-deleted | Windows-MCP | 5/5 | 0 | 2842 (2750–2843) | 2684–2859 | 7 | 5 | 0 | 5 |  |
| explorer-restore-deleted | Cua Driver | 5/5 | 0 | 1870 (1855–1876) | 1837–1889 | 6 | 0 | 0 | 5 |  |
| explorer-restore-deleted | NexusWindows | 5/5 | 0 | 4043 (4042–4139) | 3824–4433 | 5 | 0 | 0 | 5 |  |
| explorer-remove-empty-folders | Windows-MCP | 5/5 | 0 | 3643 (3640–3714) | 3438–3818 | 9 | 5 | 0 | 5 |  |
| explorer-remove-empty-folders | Cua Driver | 0/5 | 0 | 2006 (1999–2015) | 1994–2029 | 8 | 0 | 0 | 5 |  |
| explorer-remove-empty-folders | NexusWindows | 5/5 | 0 | 4279 (3791–4305) | 3314–4518 | 4 | 0 | 0 | 0 |  |
| explorer-png-list | Windows-MCP | 5/5 | 0 | 9142 (9119–9156) | 9030–9204 | 9 | 5 | 5 | 5 |  |
| explorer-png-list | Cua Driver | 0/5 | 0 | 10965 (10929–11027) | 10916–11063 | 3 | 0 | 0 | 0 |  |
| explorer-png-list | NexusWindows | 5/5 | 0 | 2215 (2207–2239) | 2138–3243 | 4 | 0 | 0 | 5 |  |
| explorer-large-files-report | Windows-MCP | 5/5 | 0 | 5291 (5270–5326) | 5192–5381 | 9 | 5 | 5 | 5 |  |
| explorer-large-files-report | Cua Driver | 0/5 | 0 | 10257 (10251–10264) | 10243–10266 | 3 | 0 | 0 | 0 |  |
| explorer-large-files-report | NexusWindows | 5/5 | 0 | 2193 (2160–2200) | 2110–2329 | 4 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Windows-MCP | 5/5 | 0 | 8428 (8272–8454) | 8135–8521 | 14 | 5 | 5 | 5 |  |
| explorer-folder-shortcut | Cua Driver | 5/5 | 0 | 4484 (4463–4499) | 4433–4500 | 12 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | NexusWindows | 5/5 | 0 | 5016 (5008–5103) | 4956–5243 | 11 | 0 | 0 | 5 |  |
| notepad-draft | Windows-MCP | 5/5 | 0 | 5797 (5773–5806) | 5731–5829 | 9 | 5 | 5 | 5 |  |
| notepad-draft | Cua Driver | 0/5 | 0 | 11288 (11169–11298) | 11157–11301 | 3 | 0 | 0 | 0 |  |
| notepad-draft | NexusWindows | 5/5 | 0 | 2189 (2182–2232) | 2175–2394 | 4 | 0 | 0 | 5 |  |
| notepad-count-word | Windows-MCP | 5/5 | 0 | 5035 (5001–5061) | 4943–5081 | 10 | 5 | 5 | 5 |  |
| notepad-count-word | Cua Driver | 0/5 | 0 | 10260 (10137–10270) | 10121–10281 | 4 | 0 | 0 | 0 |  |
| notepad-count-word | NexusWindows | 5/5 | 0 | 5040 (4979–5132) | 4978–5241 | 6 | 0 | 0 | 5 |  |
| edge-do-not-track | Windows-MCP | 0/5 | 0 | 2600 (2568–2615) | 2520–2661 | 5 | 5 | 5 | 5 |  |
| edge-do-not-track | Cua Driver | 0/5 | 0 | 1418 (1415–1446) | 1402–1448 | 6 | 0 | 5 | 5 |  |
| edge-do-not-track | NexusWindows | 0/5 | 0 | 6070 (6002–6148) | 5873–6164 | 12 | 0 | 0 | 5 |  |
| edge-duckduckgo | Windows-MCP | 0/5 | 0 | 3444 (3439–3444) | 3369–3445 | 7 | 5 | 5 | 5 |  |
| edge-duckduckgo | Cua Driver | 0/5 | 0 | 1406 (1403–1406) | 1398–1448 | 6 | 0 | 5 | 5 |  |
| edge-duckduckgo | NexusWindows | 0/5 | 0 | 5914 (5751–5962) | 5655–5993 | 9 | 0 | 0 | 5 |  |
| settings-notifications-off | Windows-MCP | 0/1 | 0 | 2275 (2275–2275) | 2275–2275 | 2 | 0 | 0 | 1 | 4 |
| settings-notifications-off | Cua Driver | 1/1 | 0 | 1756 (1756–1756) | 1756–1756 | 6 | 0 | 0 | 0 | 4 |
| settings-notifications-off | NexusWindows | 0/1 | 0 | 1208 (1208–1208) | 1208–1208 | 4 | 0 | 0 | 0 | 4 |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
