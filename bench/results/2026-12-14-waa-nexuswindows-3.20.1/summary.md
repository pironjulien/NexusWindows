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

Run 2026-12-14T11:05:19.5189267Z, Windows 24H2 26100.10253, 28 processors capped at 50 %, 5 rounds, in Windows Sandbox: true.
- NexusWindows: nexus-windows-claude 3.20.1

### By tool

| Tool | Real effect | False success | Uncertain claim | Median time, ms (p25–p75) | Median calls | Took the mouse | Injected keys | Took the foreground | Foreground not given back |
|---|---|---|---|---|---|---|---|---|---|
| NexusWindows | 86/101 | 0 | 65 | 4402 (2197–5898) | 5 | 0/101 | 0/101 | 70/101 | 0/101 |

### By task

| Task | Tool | Real effect | False success | Median time, ms (p25–p75) | Min–max, ms | Median calls | Mouse | Keyboard | Foreground | Not measured / invalid |
|---|---|---|---|---|---|---|---|---|---|---|
| settings-timezone-pacific | NexusWindows | 5/5 | 0 | 6377 (6374–6419) | 6371–6735 | 6 | 0 | 0 | 0 |  |
| settings-storage-sense-weekly | NexusWindows | 5/5 | 0 | 948 (938–951) | 905–955 | 3 | 0 | 0 | 0 |  |
| explorer-open-documents | NexusWindows | 5/5 | 0 | 1212 (1175–1285) | 1149–1287 | 2 | 0 | 0 | 0 |  |
| explorer-details-view | NexusWindows | 5/5 | 0 | 944 (932–951) | 866–976 | 2 | 0 | 0 | 0 |  |
| explorer-sort-by-modified | NexusWindows | 5/5 | 0 | 1372 (1301–1375) | 1230–1627 | 2 | 0 | 0 | 0 |  |
| explorer-show-hidden-files | NexusWindows | 0/5 | 0 | 6381 (5842–7431) | 5609–7749 | 12 | 0 | 0 | 5 |  |
| explorer-hide-file | NexusWindows | 5/5 | 0 | 4821 (4812–4870) | 4620–4886 | 7 | 0 | 0 | 5 |  |
| explorer-move-folder | NexusWindows | 5/5 | 0 | 2470 (2435–2535) | 2274–2593 | 2 | 0 | 0 | 5 |  |
| explorer-copy-and-rename | NexusWindows | 5/5 | 0 | 16195 (15994–16204) | 15107–16321 | 17 | 0 | 0 | 5 |  |
| explorer-archive-docx | NexusWindows | 5/5 | 0 | 16543 (16213–16569) | 16017–16669 | 21 | 0 | 0 | 5 |  |
| explorer-move-downloads | NexusWindows | 5/5 | 0 | 4884 (4738–5057) | 4394–6394 | 5 | 0 | 0 | 5 |  |
| explorer-restore-deleted | NexusWindows | 5/5 | 0 | 3994 (3902–4018) | 3836–4033 | 5 | 0 | 0 | 5 |  |
| explorer-remove-empty-folders | NexusWindows | 5/5 | 0 | 4155 (4144–4283) | 3986–4462 | 4 | 0 | 0 | 0 |  |
| explorer-png-list | NexusWindows | 5/5 | 0 | 2224 (2197–2354) | 2194–2748 | 4 | 0 | 0 | 5 |  |
| explorer-large-files-report | NexusWindows | 5/5 | 0 | 2204 (2172–2224) | 2171–2274 | 4 | 0 | 0 | 5 |  |
| explorer-folder-shortcut | NexusWindows | 5/5 | 0 | 5172 (5048–5315) | 5048–5353 | 11 | 0 | 0 | 5 |  |
| notepad-draft | NexusWindows | 5/5 | 0 | 2210 (2175–2212) | 2143–2287 | 4 | 0 | 0 | 5 |  |
| notepad-count-word | NexusWindows | 5/5 | 0 | 5081 (5050–5129) | 5040–5281 | 6 | 0 | 0 | 5 |  |
| edge-do-not-track | NexusWindows | 0/5 | 0 | 5910 (5899–5970) | 5899–6079 | 12 | 0 | 0 | 5 |  |
| edge-duckduckgo | NexusWindows | 0/5 | 0 | 5789 (5738–5898) | 5664–6226 | 9 | 0 | 0 | 5 |  |
| settings-notifications-off | NexusWindows | 1/1 | 0 | 4402 (4402–4402) | 4402–4402 | 6 | 0 | 0 | 0 | 4 |

Mouse: injected mouse events seen by a low-level hook, or the real cursor moved from where the bench parked it. Keyboard: injected key events. Foreground: any other window came to the front, or the user window was not in front at the end. Times run from the first MCP call to the last answer of the trial; the judge's wait is not included.
