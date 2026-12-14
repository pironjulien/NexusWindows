# WindowsAgentArena tasks: summary

Tasks and judges from [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena/tree/eb220c4dcf64babefc1bfc287edda91ab04132ed) (MIT), ported to C#; the steps are ours, carried out by the deterministic driver for each tool. This is not an official WAA score, which needs a model as the agent.

| Task | WAA task | Instruction (WAA) |
|---|---|---|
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

Run 2026-12-14T15:26:58.5795588Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.3
- Cua Driver: cua-driver 0.73.7
- Windows-MCP: windows-mcp 4.2.6

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 45/105 | 0 | 45 | 2461 (1171–7908) | 7 | 0/105 | 15/105 | 20/105 | 0/105 |
| Windows-MCP | 78/105 | 0 | 0 | 3887 (2911–5667) | 9 | 101/105 | 50/105 | 103/105 | 101/105 |
| NexusWindows | 100/105 | 0 | 85 | 4642 (2626–7105) | 5 | 0/105 | 5/105 | 50/105 | 5/105 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-timezone-pacific | Cua Driver | 0/5 | 0 | 3048 (3001–3116) | 2895–3204 | 10 | 0 | 0 | 0 |  |
| settings-timezone-pacific | Windows-MCP | 0/5 | 0 | 2862 (2328–3023) | 2309–3028 | 8 | 3 | 0 | 4 |  |
| settings-timezone-pacific | NexusWindows | 5/5 | 0 | 6904 (6727–6971) | 6691–7124 | 6 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Cua Driver | 5/5 | 0 | 2018 (1996–2038) | 1969–2157 | 7 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Windows-MCP | 3/5 | 0 | 2773 (2349–2783) | 2163–2959 | 8 | 3 | 0 | 4 |  |
| settings-storage-sense-weekly | NexusWindows | 5/5 | 0 | 1016 (1005–1032) | 972–1067 | 3 | 0 | 0 | 0 |  |
| explorer-open-documents | Cua Driver | 5/5 | 0 | 835 (828–843) | 827–844 | 2 | 0 | 0 | 0 |  |
| explorer-open-documents | Windows-MCP | 5/5 | 0 | 1054 (1036–1160) | 928–1224 | 3 | 5 | 0 | 5 |  |
| explorer-open-documents | NexusWindows | 5/5 | 0 | 1486 (1358–1524) | 1214–1532 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | Cua Driver | 5/5 | 0 | 947 (945–965) | 943–967 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | Windows-MCP | 5/5 | 0 | 1035 (968–1038) | 857–1086 | 3 | 5 | 0 | 5 |  |
| explorer-details-view | NexusWindows | 5/5 | 0 | 1009 (976–1120) | 933–1187 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Cua Driver | 5/5 | 0 | 888 (883–901) | 859–917 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Windows-MCP | 5/5 | 0 | 1007 (959–1033) | 874–1102 | 3 | 5 | 0 | 5 |  |
| explorer-sort-by-modified | NexusWindows | 5/5 | 0 | 1309 (1286–1386) | 1221–1404 | 2 | 0 | 0 | 0 |  |
| explorer-show-hidden-files | Cua Driver | 0/5 | 0 | 2597 (2550–2606) | 2542–2703 | 8 | 0 | 0 | 5 |  |
| explorer-show-hidden-files | Windows-MCP | 0/5 | 0 | 3219 (3202–3654) | 3052–3776 | 9 | 5 | 0 | 5 |  |
| explorer-show-hidden-files | NexusWindows | 0/5 | 0 | 6344 (6266–6401) | 6076–7105 | 12 | 0 | 5 | 5 |  |
| explorer-hide-file | Cua Driver | 5/5 | 0 | 3855 (3821–3953) | 3785–4368 | 10 | 0 | 0 | 5 |  |
| explorer-hide-file | Windows-MCP | 5/5 | 0 | 4694 (4500–4920) | 4366–5025 | 12 | 5 | 0 | 5 |  |
| explorer-hide-file | NexusWindows | 5/5 | 0 | 4977 (4733–5072) | 4642–5704 | 7 | 0 | 0 | 5 |  |
| explorer-move-folder | Cua Driver | 0/5 | 0 | 2461 (2460–2474) | 2457–2558 | 8 | 0 | 0 | 0 |  |
| explorer-move-folder | Windows-MCP | 5/5 | 0 | 3669 (3551–4018) | 3366–4083 | 9 | 5 | 0 | 5 |  |
| explorer-move-folder | NexusWindows | 5/5 | 0 | 2010 (1988–2288) | 1935–2321 | 2 | 0 | 0 | 0 |  |
| explorer-copy-and-rename | Cua Driver | 5/5 | 0 | 7820 (7719–7908) | 7605–7987 | 22 | 0 | 0 | 0 |  |
| explorer-copy-and-rename | Windows-MCP | 5/5 | 0 | 12786 (12678–13873) | 12533–14681 | 22 | 5 | 5 | 5 |  |
| explorer-copy-and-rename | NexusWindows | 5/5 | 0 | 15619 (15050–16481) | 14929–17645 | 19 | 0 | 0 | 0 |  |
| explorer-archive-docx | Cua Driver | 5/5 | 0 | 8971 (8953–8984) | 8942–9272 | 26 | 0 | 0 | 0 |  |
| explorer-archive-docx | Windows-MCP | 5/5 | 0 | 13716 (13132–14133) | 13029–14492 | 26 | 5 | 5 | 5 |  |
| explorer-archive-docx | NexusWindows | 5/5 | 0 | 16069 (15714–16276) | 15282–17175 | 18 | 0 | 0 | 0 |  |
| explorer-move-downloads | Cua Driver | 0/5 | 0 | 2237 (2221–2266) | 2221–2275 | 8 | 0 | 0 | 0 |  |
| explorer-move-downloads | Windows-MCP | 5/5 | 0 | 5131 (4959–5367) | 4692–5569 | 11 | 5 | 0 | 5 |  |
| explorer-move-downloads | NexusWindows | 5/5 | 0 | 4642 (4613–4763) | 4138–4980 | 5 | 0 | 0 | 0 |  |
| explorer-restore-deleted | Cua Driver | 5/5 | 0 | 1826 (1820–1881) | 1807–1890 | 6 | 0 | 0 | 5 |  |
| explorer-restore-deleted | Windows-MCP | 5/5 | 0 | 2976 (2888–3053) | 2698–3242 | 7 | 5 | 0 | 5 |  |
| explorer-restore-deleted | NexusWindows | 5/5 | 0 | 4275 (4256–4494) | 4106–4681 | 5 | 0 | 0 | 0 |  |
| explorer-remove-empty-folders | Cua Driver | 0/5 | 0 | 2019 (1993–2052) | 1979–2087 | 8 | 0 | 0 | 0 |  |
| explorer-remove-empty-folders | Windows-MCP | 5/5 | 0 | 3959 (3695–4057) | 3584–4195 | 9 | 5 | 0 | 5 |  |
| explorer-remove-empty-folders | NexusWindows | 5/5 | 0 | 3745 (3550–3872) | 3466–3933 | 4 | 0 | 0 | 0 |  |
| explorer-png-list | Cua Driver | 0/5 | 0 | 10936 (10922–11062) | 10921–11066 | 3 | 0 | 0 | 0 |  |
| explorer-png-list | Windows-MCP | 5/5 | 0 | 9490 (9410–9503) | 9104–9510 | 9 | 5 | 5 | 5 |  |
| explorer-png-list | NexusWindows | 5/5 | 0 | 2720 (2693–2726) | 2685–2795 | 4 | 0 | 0 | 5 |  |
| explorer-large-files-report | Cua Driver | 0/5 | 0 | 10160 (10142–10268) | 10121–10282 | 3 | 0 | 0 | 0 |  |
| explorer-large-files-report | Windows-MCP | 5/5 | 0 | 5493 (5400–5667) | 5304–5679 | 9 | 5 | 5 | 5 |  |
| explorer-large-files-report | NexusWindows | 5/5 | 0 | 2653 (2626–2688) | 2608–2716 | 4 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Cua Driver | 5/5 | 0 | 4417 (4406–4436) | 4350–4479 | 12 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Windows-MCP | 5/5 | 0 | 9036 (8452–9156) | 8368–9157 | 14 | 5 | 5 | 5 |  |
| explorer-folder-shortcut | NexusWindows | 5/5 | 0 | 5277 (5095–5417) | 4976–5627 | 11 | 0 | 0 | 5 |  |
| notepad-draft | Cua Driver | 0/5 | 0 | 11156 (11148–11163) | 11143–11299 | 3 | 0 | 0 | 0 |  |
| notepad-draft | Windows-MCP | 5/5 | 0 | 5989 (5845–6048) | 5801–6128 | 9 | 5 | 5 | 5 |  |
| notepad-draft | NexusWindows | 5/5 | 0 | 2722 (2689–2787) | 2661–2796 | 4 | 0 | 0 | 5 |  |
| notepad-count-word | Cua Driver | 0/5 | 0 | 10166 (10144–10305) | 10143–10311 | 4 | 0 | 0 | 0 |  |
| notepad-count-word | Windows-MCP | 5/5 | 0 | 5231 (5227–5333) | 5161–5505 | 10 | 5 | 5 | 5 |  |
| notepad-count-word | NexusWindows | 5/5 | 0 | 5510 (5468–5638) | 5389–5697 | 6 | 0 | 0 | 5 |  |
| edge-do-not-track | Cua Driver | 0/5 | 0 | 1201 (1171–1203) | 1142–1231 | 7 | 0 | 5 | 0 |  |
| edge-do-not-track | Windows-MCP | 0/5 | 0 | 3871 (3803–3887) | 3749–3898 | 7 | 5 | 5 | 5 |  |
| edge-do-not-track | NexusWindows | 5/5 | 0 | 14672 (14392–14722) | 14240–14801 | 13 | 0 | 0 | 5 |  |
| edge-font-size-largest | Cua Driver | 0/5 | 0 | 841 (840–852) | 839–854 | 7 | 0 | 5 | 0 |  |
| edge-font-size-largest | Windows-MCP | 0/5 | 0 | 2911 (2895–3000) | 2873–3048 | 5 | 5 | 5 | 5 |  |
| edge-font-size-largest | NexusWindows | 5/5 | 0 | 17365 (17349–17393) | 17285–17432 | 13 | 0 | 0 | 5 |  |
| edge-enhanced-security | Cua Driver | 0/5 | 0 | 853 (810–854) | 587–858 | 7 | 0 | 5 | 0 |  |
| edge-enhanced-security | Windows-MCP | 0/5 | 0 | 3762 (3723–3802) | 3660–3892 | 7 | 5 | 5 | 5 |  |
| edge-enhanced-security | NexusWindows | 5/5 | 0 | 9099 (9063–9230) | 8818–9333 | 6 | 0 | 0 | 5 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
