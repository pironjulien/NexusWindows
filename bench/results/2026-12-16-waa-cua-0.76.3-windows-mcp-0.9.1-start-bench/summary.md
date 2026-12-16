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

## Hand-offs

Answers that ask the user to let the tool take the foreground (counted in each trial's transcript).

| Tool | Trials with a hand-off | Hand-offs | By task |
|---|---|---|---|
| Cua Driver | 0/105 | 0 | none |
| Windows-MCP | 0/105 | 0 | none |

## Results

Run 2026-12-16T08:15:30.5800369Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- Cua Driver: cua-driver 0.76.3
- Windows-MCP: windows-mcp 4.2.10

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| Cua Driver | 80/105 | 0 | 80 | 3126 (2233–4248) | 10 | 0/105 | 35/105 | 39/105 | 24/105 |
| Windows-MCP | 78/105 | 0 | 0 | 4645 (3245–5581) | 9 | 103/105 | 50/105 | 105/105 | 103/105 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| Cua Driver | 39/105 | 40/105 |
| Windows-MCP | 105/105 | 103/105 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-timezone-pacific | Cua Driver | 0/5 | 0 | 5536 (5483–6208) | 5073–6228 | 19 | 0 | 0 | 0 |  |
| settings-timezone-pacific | Windows-MCP | 0/5 | 0 | 5547 (5489–5590) | 2259–5597 | 14 | 4 | 0 | 5 |  |
| settings-storage-sense-weekly | Cua Driver | 5/5 | 0 | 2492 (2463–2495) | 2451–2736 | 7 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | Windows-MCP | 4/5 | 0 | 2467 (2447–2500) | 2162–2508 | 8 | 4 | 0 | 5 |  |
| explorer-open-documents | Cua Driver | 5/5 | 0 | 832 (812–834) | 812–1053 | 2 | 0 | 0 | 0 |  |
| explorer-open-documents | Windows-MCP | 5/5 | 0 | 931 (917–952) | 893–974 | 3 | 5 | 0 | 5 |  |
| explorer-details-view | Cua Driver | 5/5 | 0 | 947 (937–950) | 936–968 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | Windows-MCP | 5/5 | 0 | 882 (874–891) | 840–907 | 3 | 5 | 0 | 5 |  |
| explorer-sort-by-modified | Cua Driver | 5/5 | 0 | 869 (857–879) | 857–880 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | Windows-MCP | 5/5 | 0 | 877 (871–884) | 865–899 | 3 | 5 | 0 | 5 |  |
| explorer-show-hidden-files | Cua Driver | 0/5 | 0 | 4839 (4788–4950) | 4063–5548 | 12 | 0 | 0 | 5 |  |
| explorer-show-hidden-files | Windows-MCP | 0/5 | 0 | 4624 (4610–4699) | 4609–4702 | 11 | 5 | 0 | 5 |  |
| explorer-hide-file | Cua Driver | 5/5 | 0 | 4232 (4093–4248) | 3943–4373 | 10 | 0 | 0 | 5 |  |
| explorer-hide-file | Windows-MCP | 5/5 | 0 | 4242 (4205–4274) | 4183–4368 | 12 | 5 | 0 | 5 |  |
| explorer-move-folder | Cua Driver | 5/5 | 0 | 3592 (3139–3596) | 3126–3625 | 8 | 0 | 0 | 0 |  |
| explorer-move-folder | Windows-MCP | 5/5 | 0 | 3320 (3306–3415) | 3245–3432 | 9 | 5 | 0 | 5 |  |
| explorer-copy-and-rename | Cua Driver | 5/5 | 0 | 8258 (7774–8382) | 7494–8502 | 22 | 0 | 0 | 1 |  |
| explorer-copy-and-rename | Windows-MCP | 5/5 | 0 | 12181 (12025–12234) | 11944–12246 | 22 | 5 | 5 | 5 |  |
| explorer-archive-docx | Cua Driver | 5/5 | 0 | 9433 (9417–9862) | 9335–10047 | 26 | 0 | 0 | 1 |  |
| explorer-archive-docx | Windows-MCP | 5/5 | 0 | 12811 (12806–12944) | 12525–13737 | 26 | 5 | 5 | 5 |  |
| explorer-move-downloads | Cua Driver | 5/5 | 0 | 3831 (3811–3998) | 3696–4333 | 10 | 0 | 0 | 1 |  |
| explorer-move-downloads | Windows-MCP | 5/5 | 0 | 4601 (4497–4645) | 4493–4647 | 11 | 5 | 0 | 5 |  |
| explorer-restore-deleted | Cua Driver | 5/5 | 0 | 2188 (2127–2233) | 2114–2389 | 6 | 0 | 0 | 1 |  |
| explorer-restore-deleted | Windows-MCP | 5/5 | 0 | 2636 (2593–2656) | 2569–2682 | 7 | 5 | 0 | 5 |  |
| explorer-remove-empty-folders | Cua Driver | 5/5 | 0 | 2873 (2838–3041) | 2711–3450 | 8 | 0 | 0 | 0 |  |
| explorer-remove-empty-folders | Windows-MCP | 5/5 | 0 | 3430 (3363–3446) | 3300–3459 | 9 | 5 | 0 | 5 |  |
| explorer-png-list | Cua Driver | 5/5 | 0 | 3369 (3004–3423) | 3003–3430 | 8 | 0 | 5 | 5 |  |
| explorer-png-list | Windows-MCP | 5/5 | 0 | 8972 (8902–8996) | 8895–9280 | 9 | 5 | 5 | 5 |  |
| explorer-large-files-report | Cua Driver | 5/5 | 0 | 3019 (3018–3316) | 3018–3451 | 8 | 0 | 5 | 5 |  |
| explorer-large-files-report | Windows-MCP | 4/5 | 0 | 5108 (5094–5149) | 5093–13079 | 9 | 5 | 5 | 5 |  |
| explorer-folder-shortcut | Cua Driver | 5/5 | 0 | 5376 (5339–5387) | 5336–5481 | 12 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | Windows-MCP | 5/5 | 0 | 8085 (8084–8130) | 8020–8340 | 14 | 5 | 5 | 5 |  |
| notepad-draft | Cua Driver | 5/5 | 0 | 3131 (3122–3298) | 3113–3740 | 8 | 0 | 5 | 5 |  |
| notepad-draft | Windows-MCP | 5/5 | 0 | 5615 (5581–5625) | 5575–5655 | 9 | 5 | 5 | 5 |  |
| notepad-count-word | Cua Driver | 5/5 | 0 | 3426 (3325–3444) | 3087–3858 | 10 | 0 | 5 | 5 |  |
| notepad-count-word | Windows-MCP | 5/5 | 0 | 4861 (4833–4873) | 4828–5016 | 10 | 5 | 5 | 5 |  |
| edge-do-not-track | Cua Driver | 0/5 | 0 | 2601 (2594–2617) | 2580–2749 | 11 | 0 | 5 | 0 |  |
| edge-do-not-track | Windows-MCP | 0/5 | 0 | 5145 (5137–5261) | 5114–5270 | 9 | 5 | 5 | 5 |  |
| edge-font-size-largest | Cua Driver | 0/5 | 0 | 2117 (2109–2128) | 2102–2187 | 11 | 0 | 5 | 0 |  |
| edge-font-size-largest | Windows-MCP | 0/5 | 0 | 4523 (4499–4606) | 4458–4637 | 7 | 5 | 5 | 5 |  |
| edge-enhanced-security | Cua Driver | 0/5 | 0 | 2110 (2094–2281) | 2093–2281 | 11 | 0 | 5 | 0 |  |
| edge-enhanced-security | Windows-MCP | 0/5 | 0 | 5148 (5116–5181) | 5073–5332 | 9 | 5 | 5 | 5 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
