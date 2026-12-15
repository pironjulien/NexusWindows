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
| NexusWindows | 20/105 | 115 | explorer-show-hidden-files 10, edge-do-not-track 45, edge-font-size-largest 30, edge-enhanced-security 30 |

## Results

Run 2026-12-15T15:32:46.7198185Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.7

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 85/105 | 0 | 65 | 4438 (2412–5604) | 5 | 0/105 | 0/105 | 36/105 | 0/105 |

Foreground truly held (the user's window lost activation, or the foreground read every 2 ms named another window), against foreground events:

| Tool | Foreground events | Foreground truly held |
|---|---|---|
| NexusWindows | 36/105 | 0/105 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-timezone-pacific | NexusWindows | 5/5 | 0 | 6503 (6503–6843) | 6419–7151 | 6 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | NexusWindows | 5/5 | 0 | 1071 (1011–1112) | 922–1164 | 3 | 0 | 0 | 0 |  |
| explorer-open-documents | NexusWindows | 5/5 | 0 | 1241 (1230–1324) | 1180–1364 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | NexusWindows | 5/5 | 0 | 901 (870–905) | 869–913 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | NexusWindows | 5/5 | 0 | 1252 (1251–1267) | 1245–1706 | 2 | 0 | 0 | 0 |  |
| explorer-show-hidden-files | NexusWindows | 0/5 | 0 | 7278 (7105–7420) | 6903–7479 | 12 | 0 | 0 | 5 |  |
| explorer-hide-file | NexusWindows | 5/5 | 0 | 4671 (4614–4671) | 4611–5012 | 7 | 0 | 0 | 5 |  |
| explorer-move-folder | NexusWindows | 5/5 | 0 | 2246 (2099–2292) | 1826–2358 | 2 | 0 | 0 | 0 |  |
| explorer-copy-and-rename | NexusWindows | 5/5 | 0 | 15007 (14915–15142) | 14661–15568 | 17 | 0 | 0 | 0 |  |
| explorer-archive-docx | NexusWindows | 5/5 | 0 | 16512 (16216–16642) | 15874–16960 | 21 | 0 | 0 | 0 |  |
| explorer-move-downloads | NexusWindows | 5/5 | 0 | 4302 (4294–4315) | 4144–4438 | 5 | 0 | 0 | 0 |  |
| explorer-restore-deleted | NexusWindows | 5/5 | 0 | 4089 (4057–4121) | 3931–4422 | 5 | 0 | 0 | 1 |  |
| explorer-remove-empty-folders | NexusWindows | 5/5 | 0 | 4085 (3949–4553) | 3734–5030 | 4 | 0 | 0 | 0 |  |
| explorer-png-list | NexusWindows | 5/5 | 0 | 2578 (2438–2684) | 2434–2791 | 4 | 0 | 0 | 5 |  |
| explorer-large-files-report | NexusWindows | 5/5 | 0 | 2446 (2416–2486) | 2398–2575 | 4 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | NexusWindows | 5/5 | 0 | 5502 (5282–5504) | 5203–5626 | 11 | 0 | 0 | 5 |  |
| notepad-draft | NexusWindows | 5/5 | 0 | 2424 (2421–2485) | 2412–2602 | 4 | 0 | 0 | 5 |  |
| notepad-count-word | NexusWindows | 5/5 | 0 | 5667 (5636–5670) | 5243–5878 | 6 | 0 | 0 | 5 |  |
| edge-do-not-track | NexusWindows | 0/5 | 0 | 5479 (5466–5604) | 5418–5860 | 9 | 0 | 0 | 0 |  |
| edge-font-size-largest | NexusWindows | 0/5 | 0 | 5167 (5142–5270) | 5127–5271 | 6 | 0 | 0 | 0 |  |
| edge-enhanced-security | NexusWindows | 0/5 | 0 | 5184 (5173–5237) | 5132–5259 | 6 | 0 | 0 | 0 |  |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
